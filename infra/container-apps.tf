# ============================================================
# CONTAINER APPS: PREPARE THE ENVIRONMENT USED BY FOUR WORKLOADS
# ============================================================
#
# The environment supplies shared infrastructure for the API and dashboard in apps.tf
# and the analyzer and simulator jobs in jobs.tf. Each has its own container image.
#
# Resource group -> Log Analytics workspace -> Container Apps environment
#                                              |
#                                              +-> Environment mode update
#                                              +-> Apps and jobs

# ------------------------------------------------------------
# STEP 1: Create the environment in the resource group's region.
# ------------------------------------------------------------

resource "azurerm_container_app_environment" "main" {
  name                = "${var.prefix}-env"                  # Example: rigpulse-env.
  resource_group_name = azurerm_resource_group.main.name     # Parent group in main.tf.
  location            = azurerm_resource_group.main.location # The same region as the group.

  # Choose how to collect container logs, then specify the destination workspace.
  # .id is the complete Azure resource ID. .name alone would only give "rigpulse-logs".
  logs_destination           = "log-analytics"
  log_analytics_workspace_id = azurerm_log_analytics_workspace.main.id

  # A workload profile describes the compute available to the workloads in this environment.
  # Each app and job selects the profile by the name below.
  workload_profile {
    name                  = "Consumption" # Referenced by workload_profile_name.
    workload_profile_type = "Consumption" # Azure's compute profile category.
  }
}

# ------------------------------------------------------------
# STEP 2: Request workload profiles mode through the Azure API.
# ------------------------------------------------------------

# AzureRM created the environment above. AzAPI targets that SAME environment by ID.
# The action sets the environment mode used here for running Container Apps jobs.
resource "azapi_resource_action" "standard_mode" {
  # The text before @ identifies the Azure resource type.
  # The date after @ selects the management API version used for this request.
  type        = "Microsoft.App/managedEnvironments@2026-07-01"
  resource_id = azurerm_container_app_environment.main.id # Also establishes creation order.

  # PATCH requests a partial update of the existing resource.
  # body is a Terraform object that AzAPI serializes into the request payload.
  method = "PATCH"

  # Conceptual JSON payload:
  # { "properties": { "environmentMode": "WorkloadProfiles" } }
  body = {
    properties = {
      environmentMode = "WorkloadProfiles" # Requested Azure mode, distinct from the profile name.
    }
  }
}

# The environment's ID can be available before this PATCH has finished.
# The API and analyzer therefore explicitly depend on azapi_resource_action.standard_mode.
# The web app and simulator depend on the API through their references to its hostname.
