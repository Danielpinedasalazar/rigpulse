# ---------- The analyzer: runs by itself every 10 minutes ----------
resource "azurerm_container_app_job" "analyzer" {
  name                         = "${var.prefix}-analyzer"
  resource_group_name          = azurerm_resource_group.main.name
  location                     = azurerm_resource_group.main.location
  container_app_environment_id = azurerm_container_app_environment.main.id
  workload_profile_name        = "Consumption"

  replica_timeout_in_seconds = 300 # stop it if it takes more than 5 minutes
  replica_retry_limit        = 0   # if it fails, don't retry: it runs again soon

  # cron = a way to write a schedule: minute hour day month weekday
  # */10 = every 10 minutes. * = any.
  schedule_trigger_config {
    cron_expression = "*/10 * * * *"
  }

  secret {
    name  = "db-connection"
    value = local.db_connection
  }

  template {
    container {
      name   = "analyzer"
      image  = "${var.image_prefix}-analyzer:${var.image_tag}"
      cpu    = 0.25
      memory = "0.5Gi"
      args   = ["--once"] # your option from Day 6: do one pass, then exit

      env {
        name        = "ConnectionStrings__Db"
        secret_name = "db-connection"
      }
    }
  }
  # Wait until the environment is in standard mode.
  depends_on = [azapi_resource_action.standard_mode]
}

# ---------- The simulator: runs only when you start it ----------
resource "azurerm_container_app_job" "simulator" {
  name                         = "${var.prefix}-simulator"
  resource_group_name          = azurerm_resource_group.main.name
  location                     = azurerm_resource_group.main.location
  container_app_environment_id = azurerm_container_app_environment.main.id
  workload_profile_name        = "Consumption"

  replica_timeout_in_seconds = 1800 # it never stops alone, so Azure stops it after 30 minutes
  replica_retry_limit        = 0

  # Empty = no schedule. You start it with a command.
  manual_trigger_config {}

  template {
    container {
      name   = "simulator"
      image  = "${var.image_prefix}-simulator:${var.image_tag}"
      cpu    = 0.25
      memory = "0.5Gi"

      # It only talks to the API, so it doesn't need the database password.
      env {
        name  = "Api__BaseUrl"
        value = "https://${azurerm_container_app.api.ingress[0].fqdn}"
      }
    }
  }
}