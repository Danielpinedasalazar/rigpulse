# 6 random characters for the server name,
# because that name must be unique in all of Azure.
resource "random_string" "db_suffix" {
  length  = 6
  upper   = false # no capital letters: Azure doesn't allow them here
  special = false # no symbols
}

# The admin password. It's created once and saved in the state.
resource "random_password" "db" {
  length      = 24
  special     = false # symbols like ; could break the connection string
  min_upper   = 1     # Azure asks for capitals, small letters and numbers
  min_lower   = 1
  min_numeric = 1
}

# The server: the computer that runs PostgreSQL.
resource "azurerm_postgresql_flexible_server" "main" {
  # .result = the text that random_string invented.
  name                = "${var.prefix}-db-${random_string.db_suffix.result}"
  resource_group_name = azurerm_resource_group.main.name
  location            = azurerm_resource_group.main.location

  version    = "17"              # same version as on your Mac
  sku_name   = "B_Standard_B1ms" # the size included in your free hours
  storage_mb = 32768             # 32 GB, also included

  administrator_login    = "rigpulse_admin"
  administrator_password = random_password.db.result

  # Reachable from the internet, but only by the IPs allowed below.
  public_network_access_enabled = true

  # Azure chooses the zone (the building). Don't try to change it later.
  lifecycle {
    ignore_changes = [zone]
  }
}

# The database inside the server.
resource "azurerm_postgresql_flexible_server_database" "main" {
  name      = "rigpulse"
  server_id = azurerm_postgresql_flexible_server.main.id # which server it's in
}

# Firewall rule 1: let Azure services in, so our containers can connect.
# 0.0.0.0 is a special code for "any Azure service", not "everyone".
resource "azurerm_postgresql_flexible_server_firewall_rule" "azure" {
  name             = "allow-azure-services"
  server_id        = azurerm_postgresql_flexible_server.main.id
  start_ip_address = "0.0.0.0"
  end_ip_address   = "0.0.0.0"
}

# Firewall rule 2: let your Mac in, to create the tables.
# A rule is a range of IPs. Same start and end = only one IP.
resource "azurerm_postgresql_flexible_server_firewall_rule" "my_mac" {
  name             = "allow-my-mac"
  server_id        = azurerm_postgresql_flexible_server.main.id
  start_ip_address = var.my_ip
  end_ip_address   = var.my_ip
}