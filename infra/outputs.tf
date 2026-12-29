# output = a value Terraform shows you after the apply.
output "db_host" {
  value = azurerm_postgresql_flexible_server.main.fqdn # the server's address
}

output "db_password" {
  value     = random_password.db.result
  sensitive = true # hide it on the screen
}

# The public address of your dashboard.
output "web_url" {
  value = "https://${azurerm_container_app.web.ingress[0].fqdn}"
}