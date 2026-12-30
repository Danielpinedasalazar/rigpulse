# ============================================================
# INPUTS: VALUES SHARED BY THE TERRAFORM FILES IN THIS DIRECTORY
# ============================================================
#
# variable "prefix" declares an input. var.prefix reads its effective value.
# description explains the input to a person reading the configuration.
# type = string expects text. A default is used when no override is supplied.
#
# Terraform automatically loads local.auto.tfvars in this directory.
# That Git-ignored file supplies the two inputs without defaults on this machine.

# ------------------------------------------------------------
# STEP 1: Choose the subscription and region.
# ------------------------------------------------------------

# Both Azure providers in providers.tf read this subscription identifier.
# It identifies the deployment target, while credentials come from the environment.
variable "subscription_id" {
  description = "The Azure subscription to create everything in"
  type        = string # Required input. No default subscription is assumed.
}

# main.tf uses var.location for the resource group.
# Other resources copy azurerm_resource_group.main.location to use the same region.
variable "location" {
  description = "The Azure region. Azure for Students only allows a few"
  type        = string
  default     = "canadacentral" # Azure region identifier.
}

# ------------------------------------------------------------
# STEP 2: Define the resource naming convention and client IP.
# ------------------------------------------------------------

# Example: prefix "rigpulse" produces "rigpulse-api" and "rigpulse-web".
# Changing this value changes several Azure names and may require replacements.
variable "prefix" {
  description = "The start of every resource name"
  type        = string
  default     = "rigpulse"
}

# database.tf uses this same address for both ends of the my_mac firewall range.
# Use the public IPv4 address seen by Azure. A local Wi-Fi address such as
# 192.168.1.20 identifies a device only inside its private network.
variable "my_ip" {
  description = "My public IP address"
  type        = string # The value is supplied locally and may change with the network.
}

# ------------------------------------------------------------
# STEP 3: Identify the container images Azure should run.
# ------------------------------------------------------------

# image_prefix is the shared registry path. prefix above controls Azure resource names.
# apps.tf and jobs.tf append the component name, then a colon and the image tag.
# Example: ghcr.io/danielpinedasalazar/rigpulse-api:v0.3
#          └─────────────────────────────────┘ └─┘ └──┘
#                      image_prefix            app  tag
variable "image_prefix" {
  description = "where the images are stored"
  type        = string
  default     = "ghcr.io/danielpinedasalazar/rigpulse"
}

# All four image references use this tag. The corresponding images must already
# exist in the registry and be accessible to Azure when it pulls them.
# Changing a Dockerfile locally does not publish a new image to that registry.
variable "image_tag" {
  description = "The version of the images to run"
  type        = string
  default     = "v0.3" # Image release label, independent of the Terraform provider versions.
}

# The numbers are the permanent GitHub ids of your account and your repo.
# If someone reuses your repo name one day, their ids won't match.
variable "github_subject" {
  description = "How GitHub identifies this repo when it asks Azure for access"
  type        = string
  default     = "repo:Danielpinedasalazar@117451826/rigpulse@1494423790"
}

# No default, because your repo is public and your email shouldn't be in it.
variable "alert_email" {
  description = "Where Azure sends the budget warning"
  type        = string
}