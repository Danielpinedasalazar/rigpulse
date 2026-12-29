# The shared place where the API, web and jobs will run.
# It's empty for now: we add the containers on Day 12.
resource "azurerm_container_app_environment" "main" {
  name                = "${var.prefix}-env"
  resource_group_name = azurerm_resource_group.main.name
  location            = azurerm_resource_group.main.location

  # Send what the containers print to our workspace.
  # In the cloud, this replaces "docker compose logs".
  logs_destination           = "log-analytics"
  log_analytics_workspace_id = azurerm_log_analytics_workspace.main.id

  # Consumption = pay only while a container is running.
  # Azure adds this by itself, so we write it to match.
  workload_profile {
    name                  = "Consumption"
    workload_profile_type = "Consumption"
  }
}

# Azure creates the environment in "Express" mode, which doesn't allow jobs.
# This changes it to the standard mode.
resource "azapi_resource_action" "standard_mode" {
  # What we're changing, and the version of Azure's API to use.
  type        = "Microsoft.App/managedEnvironments@2026-07-01"
  resource_id = azurerm_container_app_environment.main.id

  # PATCH = change only what's in the body, and leave the rest as it is.
  method = "PATCH"

  body = {
    properties = {
      environmentMode = "WorkloadProfiles" # Azure's name for the standard mode
    }
  }
}