# The storage where all logs are saved.
resource "azurerm_log_analytics_workspace" "main" {
  name = "${var.prefix}-logs" # "rigpulse-logs"

  # Read values from the resource group in main.tf: type.nickname.property
  # This also tells Terraform to create the group before this.
  resource_group_name = azurerm_resource_group.main.name
  location            = azurerm_resource_group.main.location

  sku               = "PerGB2018" # Price plan: pay per GB of logs.
  retention_in_days = 30          # Delete logs after 30 days.
  daily_quota_gb    = 0.1         # Stop saving logs after about 0.1 GB per day, to limit cost.
}

# Shows the API's requests, errors and response times.
resource "azurerm_application_insights" "main" {
  name                = "${var.prefix}-insights"
  resource_group_name = azurerm_resource_group.main.name
  location            = azurerm_resource_group.main.location

  # Save its data in the workspace above.
  # id = the full Azure address of that workspace.
  workspace_id = azurerm_log_analytics_workspace.main.id

  application_type     = "web" # We are monitoring a web app.
  daily_data_cap_in_gb = 0.1   # Its own daily limit.
}