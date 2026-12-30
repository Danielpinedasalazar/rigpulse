# ============================================================
# RIGPULSE INFRASTRUCTURE: CREATE THE AZURE RESOURCE GROUP
# ============================================================
#
# Terraform reads the .tf files in this directory as one module.
# A module is a collection of declarations that Terraform evaluates together.
# main.tf is a convenient starting point for reading this project.
# File names do not determine the order in which Azure resources are created.
#
# Suggested reading order:
#   1. providers.tf       Select the plugins that understand these resource types.
#   2. variables.tf       Define the inputs shared across the module.
#   3. main.tf            Define the resource group used by the other Azure resources.
#   4. monitoring.tf      Create a destination for logs and application telemetry.
#   5. container-apps.tf  Configure the environment shared by the apps and jobs.
#   6. database.tf        Create the PostgreSQL server, database and firewall rules.
#   7. apps.tf            Define the API and React dashboard hosted by nginx.
#   8. jobs.tf            Schedule the analyzer and define the manual simulator.
#   9. outputs.tf         Expose selected results of the deployment.

# ------------------------------------------------------------
# STEP 1: Give the resource a Terraform address.
# ------------------------------------------------------------
#
# resource declares an object Terraform will manage.
# "azurerm_resource_group" is the resource type supplied by the AzureRM provider.
# "main" is the local label we chose for this particular resource group.
#
# Together they form the address azurerm_resource_group.main.
# Other resources can reuse the label "main" because their types are different.
resource "azurerm_resource_group" "main" {
  # ------------------------------------------------------------
  # STEP 2: Give the group its Azure name and location.
  # ------------------------------------------------------------

  # var.prefix reads the input named "prefix" in variables.tf.
  # ${...} evaluates the expression inside the braces and inserts its value.
  # With the default prefix, "rigpulse" + "-rg" becomes "rigpulse-rg".
  name     = "${var.prefix}-rg"
  location = var.location # Defaults to the Azure region "canadacentral".

  # Example from database.tf:
  # resource_group_name = azurerm_resource_group.main.name
  #
  # The final .name reads the Azure group name defined above.
  # Terraform also recognizes the dependency and creates the group before the server.
}
