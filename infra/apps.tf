# ============================================================
# SHARED SETTING: BUILD THE POSTGRESQL CONNECTION STRING
# ============================================================

# locals defines reusable expressions inside this Terraform module.
# The block is named locals, but references use the singular form local.db_connection.
#
# Follow the values from database.tf into the C# application:
#   Host      = .fqdn, the server's DNS hostname.
#   Database  = rigpulse, the database created inside that server.
#   Username  = the server's administrator_login.
#   Password  = the same generated result used for administrator_password.
#   Ssl Mode  = Require, so the client requires an encrypted connection.
#
# The API and analyzer both need this value. The web app and simulator use HTTP instead.
locals {
  db_connection = "Host=${azurerm_postgresql_flexible_server.main.fqdn};Database=rigpulse;Username=rigpulse_admin;Password=${random_password.db.result};Ssl Mode=Require"
}

# The references above create dependencies on the server and password.
# Database=rigpulse is literal text. It creates no Terraform dependency on the separate
# database resource, its firewall rules or the EF Core migrations.

# ============================================================
# APP 1: HOST THE ASP.NET CORE API
# ============================================================

# This resource is addressed as azurerm_container_app.api inside Terraform.
# Azure sees the name calculated below, normally "rigpulse-api".
resource "azurerm_container_app" "api" {
  name                         = "${var.prefix}-api"
  resource_group_name          = azurerm_resource_group.main.name          # Parent Azure resource group.
  container_app_environment_id = azurerm_container_app_environment.main.id # Shared hosting environment.
  workload_profile_name        = "Consumption"                             # Profile from container-apps.tf.
  revision_mode                = "Single"                                  # One active revision after rollout.

  # Gives the API its own identity, the one from ai.tf.
  # The code uses it to get a token for the model.
  identity {
    type         = "UserAssigned" # We created it ourselves, separately from the app.
    identity_ids = [azurerm_user_assigned_identity.api.id]
  }

  # ------------------------------------------------------------
  # STEP 1: Store the connection string under an app secret name.
  # ------------------------------------------------------------

  # name is the lookup key used by secret_name below.
  # value contains the full connection string. The secret can also exist in Terraform state.
  secret {
    name  = "db-connection"
    value = local.db_connection
  }

  # Tells the API where to send its data. Terraform reads it from the
  # Application Insights resource, so you never copy it by hand.
  secret {
    name  = "appinsights-connection"
    value = azurerm_application_insights.main.connection_string
  }

  # ------------------------------------------------------------
  # STEP 2: Route incoming HTTP requests to the API process.
  # ------------------------------------------------------------

  # Ingress is the entry point for incoming requests.
  # Example: an HTTPS request to the API hostname can reach /api/equipment on port 8080.
  ingress {
    external_enabled = true # Expose the API outside the Container Apps environment.
    target_port      = 8080 # Port used inside the ASP.NET container.

    # A revision is a deployed version of the app's template.
    # Route all incoming traffic to the latest revision after it becomes ready.
    traffic_weight {
      latest_revision = true
      percentage      = 100
    }
  }

  # ------------------------------------------------------------
  # STEP 3: Choose the image, replica range and resources per copy.
  # ------------------------------------------------------------

  # A replica is a running instance of a revision.
  # With zero replicas, the API's AlertPublisher background service also stops polling.
  # An incoming request can incur startup time while a new replica starts.
  template {
    min_replicas = 0 # Allow scale-down to zero when idle.
    max_replicas = 1 # Cap this revision at one running copy.

    container {
      # Terraform combines two variables and the component suffix "-api".
      # With the defaults: ghcr.io/danielpinedasalazar/rigpulse-api:v0.3
      name   = "api"
      image  = "${var.image_prefix}-api:${var.image_tag}"
      cpu    = 0.25    # One quarter of a virtual CPU.
      memory = "0.5Gi" # Half a gibibyte, or 512 MiB.

      # --------------------------------------------------------
      # STEP 4: Supply configuration to the running C# application.
      # --------------------------------------------------------

      # .NET translates double underscores into nested configuration keys.
      # ConnectionStrings__Db -> ConnectionStrings:Db -> GetConnectionString("Db").
      # RigPulse.Api/Program.cs passes this value to the PostgreSQL provider.
      env {
        name        = "ConnectionStrings__Db" # Environment variable visible to .NET.
        secret_name = "db-connection"         # Retrieve the app secret defined above.
      }

      # Program.cs reads this to choose the model.
      # To turn the AI off again, change it to "None" and apply.
      env {
        name  = "AI__Provider"
        value = "Azure"
      }

      # The address of the AI account. The code adds the rest of each path.
      env {
        name  = "AI__Azure__Endpoint"
        value = "https://${azurerm_cognitive_account.ai.custom_subdomain_name}.openai.azure.com/openai/v1/"
      }

      # The deployment name: "chat".
      env {
        name  = "AI__Azure__Deployment"
        value = azurerm_cognitive_deployment.chat.name
      }

      # An app can have several identities, so we say which one to use.
      env {
        name  = "AI__Azure__ClientId"
        value = azurerm_user_assigned_identity.api.client_id
      }

      # Program.cs looks for this exact name.
      env {
        name        = "APPLICATIONINSIGHTS_CONNECTION_STRING"
        secret_name = "appinsights-connection"
      }

      # Azure calls this address again and again.
      # If it fails several times in a row, Azure restarts the container.
      liveness_probe {
        transport     = "HTTP"
        port          = 8080
        path          = "/alive"
        initial_delay = 30 # Seconds to wait first, so the API has time to start.
      }
    }
  }

  # The template refers to the environment ID but uses no result from the PATCH action.
  # depends_on explicitly tells Terraform to finish that action before creating this app.
  depends_on = [azapi_resource_action.standard_mode]

  # GitHub Actions changes the image on every deploy.
  # Terraform must not change it back.
  lifecycle {
    ignore_changes = [template[0].container[0].image]
  }
}

# ============================================================
# APP 2: SERVE THE REACT DASHBOARD THROUGH NGINX
# ============================================================

# Both apps share an environment. Each receives its own ingress hostname.
# They can both listen on internal port 8080 because they run separately.
resource "azurerm_container_app" "web" {
  name                         = "${var.prefix}-web" # Example: rigpulse-web.
  resource_group_name          = azurerm_resource_group.main.name
  container_app_environment_id = azurerm_container_app_environment.main.id
  workload_profile_name        = "Consumption"
  revision_mode                = "Single"

  # ------------------------------------------------------------
  # STEP 1: Publish the browser-facing hostname.
  # ------------------------------------------------------------

  # outputs.tf reads this ingress address to produce web_url.
  # nginx serves the built React files and forwards /api/ and /hubs/ requests.
  ingress {
    external_enabled = true # The browser can reach the dashboard over the internet.
    target_port      = 8080 # Matches listen 8080 in web/nginx/default.conf.template.

    traffic_weight {
      latest_revision = true # Choose the latest deployed web revision.
      percentage      = 100  # Send it all dashboard traffic.
    }
  }

  # ------------------------------------------------------------
  # STEP 2: Run the nginx image and tell it where to find the API.
  # ------------------------------------------------------------

  template {
    min_replicas = 0 # Permit idle shutdown independently of the API.
    max_replicas = 1 # At most one replica of this web revision.

    container {
      name   = "web"
      image  = "${var.image_prefix}-web:${var.image_tag}" # Published from web/Dockerfile.
      cpu    = 0.25
      memory = "0.5Gi"

      # api selects the OTHER Container App, the ASP.NET service defined above.
      # ingress[0] takes its first ingress entry. .fqdn reads its assigned hostname.
      # Terraform infers a dependency on the API from this reference.
      #
      # Example request path:
      # React fetch('/api/equipment') -> nginx -> https://<api-host>/api/equipment
      # At startup nginx substitutes API_URL into its template. React uses relative URLs.
      env {
        name  = "API_URL"
        value = "https://${azurerm_container_app.api.ingress[0].fqdn}"
      }
    }
  }
  # GitHub Actions changes the image on every deploy.
  # Terraform must not change it back.
  lifecycle {
    ignore_changes = [template[0].container[0].image]
  }
}
