# locals = a value we calculate once and reuse with local.name
locals {
  # The API and the analyzer both need it.
  db_connection = "Host=${azurerm_postgresql_flexible_server.main.fqdn};Database=rigpulse;Username=rigpulse_admin;Password=${random_password.db.result};Ssl Mode=Require"
}

# ---------- The API ----------
resource "azurerm_container_app" "api" {
  name                         = "${var.prefix}-api"
  resource_group_name          = azurerm_resource_group.main.name
  container_app_environment_id = azurerm_container_app_environment.main.id # the building it lives in
  workload_profile_name        = "Consumption"                             # pay only while it runs
  revision_mode                = "Single"                                  # only one version at a time

  # A value Azure keeps hidden. The container uses it by name, below.
  secret {
    name  = "db-connection"
    value = local.db_connection
  }

  # ingress = the door for requests. Azure gives it an HTTPS URL.
  ingress {
    external_enabled = true # reachable from the internet
    target_port      = 8080 # the port the API listens on, inside the container

    # Send 100% of the visits to the newest version.
    traffic_weight {
      latest_revision = true
      percentage      = 100
    }
  }

  # template = what to run, and how many copies.
  template {
    min_replicas = 0 # nobody uses it: turn it off, so it costs nothing
    max_replicas = 1 # never more than one copy

    container {
      name   = "api"
      image  = "${var.image_prefix}-api:${var.image_tag}" # ...rigpulse-api:v0.3
      cpu    = 0.25                                       # a quarter of a processor
      memory = "0.5Gi"                                    # half a GB

      # secret_name = take the value from the secret above.
      env {
        name        = "ConnectionStrings__Db"
        secret_name = "db-connection"
      }

      # value = a normal text, not secret.
      env {
        name  = "AI__Provider"
        value = "None"
      }
    }
  }
  # Wait until the environment is in standard mode.
  depends_on = [azapi_resource_action.standard_mode]
}

# ---------- The dashboard ----------
resource "azurerm_container_app" "web" {
  name                         = "${var.prefix}-web"
  resource_group_name          = azurerm_resource_group.main.name
  container_app_environment_id = azurerm_container_app_environment.main.id
  workload_profile_name        = "Consumption"
  revision_mode                = "Single"

  ingress {
    external_enabled = true
    target_port      = 8080 # nginx listens here

    traffic_weight {
      latest_revision = true
      percentage      = 100
    }
  }

  template {
    min_replicas = 0
    max_replicas = 1

    container {
      name   = "web"
      image  = "${var.image_prefix}-web:${var.image_tag}"
      cpu    = 0.25
      memory = "0.5Gi"

      # fqdn = the API's address, which Azure chooses.
      # ingress[0] = the first (and only) ingress of the API.
      env {
        name  = "API_URL"
        value = "https://${azurerm_container_app.api.ingress[0].fqdn}"
      }
    }
  }
}