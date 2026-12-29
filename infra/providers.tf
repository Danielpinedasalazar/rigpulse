# Settings for Terraform itself.
terraform {
  # A provider is a plugin that knows how to talk to one cloud.
  required_providers {
    # azurerm = the plugin for Azure.
    azurerm = {
      source  = "hashicorp/azurerm" # where to download it from
      version = "~> 4.0"            # any 4.x version, but never 5.0
    }

    # random = a plugin that invents names and passwords.
    random = {
      source  = "hashicorp/random"
      version = "~> 3.0"
    }

    # azapi = talks directly to Azure, for settings azurerm doesn't have yet.
    azapi = {
      source  = "Azure/azapi"
      version = "~> 2.0"
    }
  }
}

# How to connect to Azure. It uses your "az login", so there is no password here.
provider "azurerm" {
  # Required by the plugin, even when it's empty.
  features {}

  # Which Azure account to use. var.x = "the value of the variable x".
  subscription_id = var.subscription_id
}

provider "azapi" {
  subscription_id = var.subscription_id
}