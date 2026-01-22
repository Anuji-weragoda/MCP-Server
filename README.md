
# Time Zone Helper MCP Server

The **Time Zone Helper MCP Server** implements the **Model Context Protocol (MCP)** to provide timezone-related operations for AI models and automation tools.

It supports:

* **Timezone operations** – list, get info, convert between timezones
* **Business day calculations** – compute working days excluding weekends and holidays
* **Meeting windows** – suggest meeting times across multiple timezones
* **Countdowns** – calculate time until a target datetime
* **Dynamic holiday management** – view and update holidays by country

---

## MCP Protocol Endpoints

1. **POST /mcp/tools** – Get all available tools
2. **POST /mcp/execute** – Execute a tool with parameters

---

## Available Tools

| Tool                        | Purpose                             |
| --------------------------- | ----------------------------------- |
| `list_timezones`          | List all timezones                  |
| `get_timezone_info`       | Get detailed timezone info          |
| `convert_timezone`        | Convert datetime between timezones  |
| `find_meeting_windows`    | Find optimal meeting times          |
| `calculate_countdown`     | Calculate countdown to a datetime   |
| `calculate_business_days` | Compute business days between dates |

---

## Error Handling

* **400 Bad Request** – Invalid parameters or missing fields
* **500 Internal Server Error** – Unexpected server errors

---

## Testing

Use the `mcp-tests.http` file with VS Code REST Client to test all endpoints.

---

This version is  **simple, clear, and developer-friendly** .

If you want, I can also make an **even shorter one-paragraph version** suitable for the top of the README. Do you want me to do that?

it can update holidays and view holidays

Perfect! Here’s an updated **simple README** including holiday management:

---

# Time Zone Helper MCP Server

The **Time Zone Helper MCP Server** implements the **Model Context Protocol (MCP)** to provide timezone and calendar operations for AI models and automation tools.

It supports:

* **Timezone operations** – list, get info, convert between timezones
* **Business day calculations** – compute working days excluding weekends and holidays
* **Meeting windows** – suggest meeting times across multiple timezones
* **Countdowns** – calculate time until a target datetime
* **Holiday management** – view and dynamically update holidays by country

---

## MCP Protocol Endpoints

1. **POST /mcp/tools** – Get all available tools
2. **POST /mcp/execute** – Execute a tool with parameters

---

## Available Tools

| Tool                        | Purpose                             |
| --------------------------- | ----------------------------------- |
| `list_timezones`          | List all timezones                  |
| `get_timezone_info`       | Get detailed timezone info          |
| `convert_timezone`        | Convert datetime between timezones  |
| `find_meeting_windows`    | Find optimal meeting times          |
| `calculate_countdown`     | Calculate countdown to a datetime   |
| `calculate_business_days` | Compute business days between dates |
| `view_holidays`           | View configured holidays by country |
| `update_holidays`         | Add or update holidays dynamically  |

---

## Error Handling

* **400 Bad Request** – Invalid parameters or missing fields
* **500 Internal Server Error** – Unexpected server errors
