# resource "TYPE" "NICKNAME"
# TYPE     = what to create. The plugin defines these names.
# NICKNAME = how we call it inside these files. Azure never sees it.
resource "azurerm_resource_group" "main" {
  # The real name in Azure. "${...}" puts a value inside a text: "rigpulse-rg".
  name     = "${var.prefix}-rg"
  location = var.location
}