# ============================================================
# MONITORING: COLLECT LOGS AND DEFINE APPLICATION INSIGHTS
# ============================================================
#
# A sensor reading and a log entry serve different purposes.
# Example: Reading.Vibration = 3.9 belongs to a row in PostgreSQL.
# An ILogger message such as "Pass finished: 1 new alerts" helps explain what ran.

# ------------------------------------------------------------
# STEP 1: Create the Log Analytics workspace.
# ------------------------------------------------------------

# The workspace is where Azure can collect and query log records.
# container-apps.tf passes this resource's .id to the shared environment.
resource "azurerm_log_analytics_workspace" "main" {
  name = "${var.prefix}-logs" # With default inputs, the Azure name is "rigpulse-logs".

  # Reading .name and .location creates an implicit dependency on the resource group.
  # Terraform orders these operations even though the group lives in another file.
  resource_group_name = azurerm_resource_group.main.name
  location            = azurerm_resource_group.main.location

  # Retention controls how long records are kept. The quota concerns new data per day.
  # Reaching the quota can leave gaps in the logs available for troubleshooting.
  sku               = "PerGB2018" # Workspace pricing tier.
  retention_in_days = 30          # Default retention period for this workspace.
  daily_quota_gb    = 0.1         # Daily ingestion limit in GB, independent of retention.
}

# ------------------------------------------------------------
# STEP 2: Attach an Application Insights resource to the workspace.
# ------------------------------------------------------------

# Application Insights can receive web request durations, exceptions and other telemetry.
# The workspace_id reference links its storage to the workspace created above.
# The two resources use the same local label "main" but have different resource types.
resource "azurerm_application_insights" "main" {
  name                = "${var.prefix}-insights"
  resource_group_name = azurerm_resource_group.main.name
  location            = azurerm_resource_group.main.location

  workspace_id = azurerm_log_analytics_workspace.main.id # Full Azure resource ID.

  application_type     = "web" # Describes the type of application being monitored.
  daily_data_cap_in_gb = 0.1   # Separate Application Insights data cap.
}

# IMPORTANT: creating Application Insights provisions a destination for telemetry.
# The current API template in apps.tf supplies no Application Insights connection string.
# Container console logs have a separate path through the environment in container-apps.tf.
