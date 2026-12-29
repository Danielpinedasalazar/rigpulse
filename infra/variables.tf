# No default, so Terraform needs you to give it a value (file 5).
variable "subscription_id" {
  description = "The Azure subscription to create everything in"
  type        = string
}

variable "location" {
  description = "The Azure region. Azure for Students only allows a few"
  type        = string
  default     = "canadacentral" # the one in your NOTES.md
}

variable "prefix" {
  description = "The start of every resource name"
  type        = string
  default     = "rigpulse"
}

# No default: your IP is private, so it goes in local.auto.tfvars.
variable "my_ip" {
  description = "My public IP address"
  type        = string
}

variable "image_prefix" {
  description = "where the images are stored"
  type        = string
  default     = "ghcr.io/danielpinedasalazar/rigpulse"
}

variable "image_tag" {
  description = "The version of the images to run"
  type        = string
  default     = "v0.3"
}