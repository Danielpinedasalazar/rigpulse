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