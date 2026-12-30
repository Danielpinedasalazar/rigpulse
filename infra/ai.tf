# The AI account. It can hold several models.
resource "azurerm_cognitive_account" "ai" {
  # The suffix makes the name unique in all of Azure, like your database.
  name                  = "${var.prefix}-ai-${random_string.db_suffix.result}"
  custom_subdomain_name = "${var.prefix}-ai-${random_string.db_suffix.result}"
  resource_group_name   = azurerm_resource_group.main.name
  location              = azurerm_resource_group.main.location
  kind                  = "AIServices"
  sku_name              = "S0" # Pay per use.

  # Turns off API keys. Only identities with permission can enter.
  local_auth_enabled = false

  # Allows projects inside the account. Azure asks for an identity to do this.
  project_management_enabled = true
  identity {
    type = "SystemAssigned" # Azure creates it and deletes it with the account.
  }
}

resource "azurerm_cognitive_account_project" "main" {
  name                 = var.prefix
  cognitive_account_id = azurerm_cognitive_account.ai.id
  location             = azurerm_resource_group.main.location

  identity {
    type = "SystemAssigned"
  }
}

# The model, ready to use.
resource "azurerm_cognitive_deployment" "chat" {
  name                 = "chat" # Your code will use this name, not the model's.
  cognitive_account_id = azurerm_cognitive_account.ai.id

  # Nothing here mentions the project, so we must say it goes first.
  depends_on = [azurerm_cognitive_account_project.main]

  model {
    format  = "OpenAI-OSS" # OSS = open source software.
    name    = "gpt-oss-120b"
    version = "1"
  }

  sku {
    name     = "GlobalStandard" # Pay per token. $0 if nobody asks anything.
    capacity = 20               # Limit: about 20,000 tokens per minute.
  }
}

# The account your API will use to enter.
resource "azurerm_user_assigned_identity" "api" {
  name                = "${var.prefix}-api"
  resource_group_name = azurerm_resource_group.main.name
  location            = azurerm_resource_group.main.location
}

# The API can use the models, but it can't change or delete them.
resource "azurerm_role_assignment" "api_ai" {
  scope                = azurerm_cognitive_account.ai.id
  role_definition_name = "Cognitive Services OpenAI User"
  principal_id         = azurerm_user_assigned_identity.api.principal_id
  principal_type       = "ServicePrincipal"
}