# ============================================================
# STEP 1: SELECT THE PROVIDERS THIS MODULE REQUIRES
# ============================================================
#
# A provider is a plugin that implements Terraform resource types.
# The terraform block configures Terraform itself.
# required_providers tells terraform init which plugins to install.
terraform {
  required_providers {
    # azurerm is the local provider name used by types such as
    # azurerm_resource_group and azurerm_postgresql_flexible_server.
    azurerm = {
      source  = "hashicorp/azurerm" # Registry namespace / provider name.
      version = "~> 4.0"            # At least 4.0 and below 5.0.
    }

    # The Random provider creates the database name suffix and password.
    # It records the results in Terraform state so an ordinary plan can reuse them.
    random = {
      source  = "hashicorp/random"
      version = "~> 3.0" # Allow compatible versions in the 3.x series.
    }

    # AzAPI sends requests to Azure Resource Manager using an explicit API version.
    # container-apps.tf uses it to PATCH the managed environment's mode.
    azapi = {
      source  = "Azure/azapi"
      version = "~> 2.0" # Allow 2.x releases and exclude 3.0.
    }
  }
}

# ~> sets an allowed range. The version actually selected for each provider
# is recorded with its checksums in the generated .terraform.lock.hcl file.
# Example: a 4.x AzureRM release can satisfy "~> 4.0", while 5.0 cannot.

# ============================================================
# STEP 2: CONFIGURE BOTH AZURE PROVIDERS
# ============================================================

# The provider block supplies settings used when Terraform talks to Azure.
# Authentication comes from the execution environment, for example an Azure CLI login.
# subscription_id chooses the target subscription. It does not authenticate the user.
provider "azurerm" {
  # AzureRM requires this block. Empty braces keep its default feature settings.
  features {}

  # var.subscription_id is declared in variables.tf and has no default value.
  subscription_id = var.subscription_id
}

# This separate provider targets the same subscription as AzureRM.
# In container-apps.tf the resource_id determines which environment receives the PATCH.
provider "azapi" {
  subscription_id = var.subscription_id
}

# The Random provider needs no additional settings for the resources in database.tf.
