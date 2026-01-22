using MCPServer.Services;

namespace MCPServer.MCP;

public class MCPToolRegistry
{
    private readonly List<MCPToolDefinition> _tools;

    public MCPToolRegistry()
    {
        _tools = InitializeTools();
    }

        public List<MCPToolDefinition> GetToolDefinitions() => _tools;

        private static List<MCPToolDefinition> InitializeTools()
    {
        return new List<MCPToolDefinition>
        {
            // List Timezones Tool
            new MCPToolDefinition
            {
                Name = "list_timezones",
                Description = "Get all available timezones with optional search filter. Returns a list of timezone IDs, display names, and UTC offsets.",
                InputSchema = new MCPInputSchema
                {
                    Properties = new Dictionary<string, MCPProperty>
                    {
                        ["search"] = new MCPProperty
                        {
                            Type = "string",
                            Description = "Optional search query to filter timezones by ID, display name, or standard name"
                        }
                    },
                    Required = new List<string>()
                }
            },

            // Get Timezone Info Tool
            new MCPToolDefinition
            {
                Name = "get_timezone_info",
                Description = "Get detailed information about a specific timezone including current time, UTC offset, DST status, standard and daylight names.",
                InputSchema = new MCPInputSchema
                {
                    Properties = new Dictionary<string, MCPProperty>
                    {
                        ["timezoneId"] = new MCPProperty
                        {
                            Type = "string",
                            Description = "The timezone identifier (e.g., 'Pacific Standard Time', 'Eastern Standard Time', 'UTC')"
                        }
                    },
                    Required = new List<string> { "timezoneId" }
                }
            },

            // Convert Timezone Tool
            new MCPToolDefinition
            {
                Name = "convert_timezone",
                Description = "Convert a datetime from one timezone to another. Handles DST transitions automatically and returns UTC offsets for both timezones.",
                InputSchema = new MCPInputSchema
                {
                    Properties = new Dictionary<string, MCPProperty>
                    {
                        ["sourceTimezone"] = new MCPProperty
                        {
                            Type = "string",
                            Description = "Source timezone identifier (e.g., 'Pacific Standard Time')"
                        },
                        ["targetTimezone"] = new MCPProperty
                        {
                            Type = "string",
                            Description = "Target timezone identifier (e.g., 'Eastern Standard Time')"
                        },
                        ["dateTime"] = new MCPProperty
                        {
                            Type = "string",
                            Format = "date-time",
                            Description = "The datetime to convert in ISO 8601 format (e.g., '2025-12-31T10:00:00')"
                        }
                    },
                    Required = new List<string> { "sourceTimezone", "targetTimezone", "dateTime" }
                }
            },

            // Meeting Finder Tool
            new MCPToolDefinition
            {
                Name = "find_meeting_windows",
                Description = "Find optimal meeting times across multiple timezones and countries based on country-specific work hours. Automatically handles different work schedules (e.g., US Mon-Fri 9-5, UAE Sun-Thu 9-5). Returns overlapping time slots when all participants are working.",
                InputSchema = new MCPInputSchema
                {
                    Properties = new Dictionary<string, MCPProperty>
                    {
                        ["participants"] = new MCPProperty
                        {
                            Type = "array",
                            Description = "List of meeting participants with their timezone and country",
                            Items = new MCPProperty
                            {
                                Type = "object",
                                Description = "Participant information with timezone and country code"
                            }
                        },
                        ["date"] = new MCPProperty
                        {
                            Type = "string",
                            Format = "date",
                            Description = "The date to find meeting times for (e.g., '2026-01-15')"
                        },
                        ["customStartHour"] = new MCPProperty
                        {
                            Type = "integer",
                            Description = "Optional: Override default work start hour (0-23) for all participants",
                            Minimum = 0,
                            Maximum = 23
                        },
                        ["customEndHour"] = new MCPProperty
                        {
                            Type = "integer",
                            Description = "Optional: Override default work end hour (0-23) for all participants",
                            Minimum = 0,
                            Maximum = 23
                        }
                    },
                    Required = new List<string> { "participants", "date" }
                }
            },

            // Countdown Tool
            new MCPToolDefinition
            {
                Name = "calculate_countdown",
                Description = "Calculate countdown to a target datetime. Returns days, hours, minutes, seconds remaining, and whether the date is in the past.",
                InputSchema = new MCPInputSchema
                {
                    Properties = new Dictionary<string, MCPProperty>
                    {
                        ["targetDateTime"] = new MCPProperty
                        {
                            Type = "string",
                            Format = "date-time",
                            Description = "The target datetime to count down to in ISO 8601 format"
                        },
                        ["sourceTimezone"] = new MCPProperty
                        {
                            Type = "string",
                            Description = "The timezone of the target datetime"
                        }
                    },
                    Required = new List<string> { "targetDateTime", "sourceTimezone" }
                }
            },

            // Business Days Calculator Tool
            new MCPToolDefinition
            {
                Name = "calculate_business_days",
                Description = "Calculate business days between two dates, excluding weekends and holidays. Supports US federal holidays.",
                InputSchema = new MCPInputSchema
                {
                    Properties = new Dictionary<string, MCPProperty>
                    {
                        ["startDate"] = new MCPProperty
                        {
                            Type = "string",
                            Format = "date",
                            Description = "Start date in ISO 8601 format (e.g., '2025-01-01')"
                        },
                        ["endDate"] = new MCPProperty
                        {
                            Type = "string",
                            Format = "date",
                            Description = "End date in ISO 8601 format (e.g., '2025-12-31')"
                        },
                        ["countryCode"] = new MCPProperty
                        {
                            Type = "string",
                            Description = "Country code for holiday calculation (default: 'US')"
                        }
                    },
                    Required = new List<string> { "startDate", "endDate" }
                }
            },

            // View Holidays Tool
            new MCPToolDefinition
            {
                Name = "view_holidays",
                Description = "View currently configured holidays in the Lambda environment. Returns all holidays loaded from the HOLIDAYS environment variable, grouped by country code.",
                InputSchema = new MCPInputSchema
                {
                    Properties = new Dictionary<string, MCPProperty>
                    {
                        ["countryCode"] = new MCPProperty
                        {
                            Type = "string",
                            Description = "Optional country code to filter holidays (e.g., 'US', 'NZ', 'UK'). If not provided, returns all holidays."
                        }
                    },
                    Required = new List<string>()
                }
            },

            // Update Holidays Tool
            new MCPToolDefinition
            {
                Name = "update_holidays",
                Description = "Add holidays to AWS Lambda by country. For a single day holiday, use same date for start/end. Example: To add Jan 30 2026 as US holiday: {\"US\":[{\"start\":\"2026-01-30T00:00:00-05:00\",\"end\":\"2026-01-30T23:59:59-05:00\"}]}. For multi-day: {\"UK\":[{\"start\":\"2026-12-25T00:00:00+00:00\",\"end\":\"2026-12-28T23:59:59+00:00\"}]}. By default appends to existing holidays (doesn't replace).",
                InputSchema = new MCPInputSchema
                {
                    Properties = new Dictionary<string, MCPProperty>
                    {
                        ["holidayRanges"] = new MCPProperty
                        {
                            Type = "object",
                            Description = "Object with country codes (US, UK, AU, NZ, etc.) as keys and arrays of holiday ranges as values. Each range needs 'start' and 'end' in ISO 8601 format with timezone (e.g., '2026-01-30T00:00:00-05:00' for US Eastern time). For single-day holidays, set start to 00:00:00 and end to 23:59:59 of the same date."
                        },
                        ["replace"] = new MCPProperty
                        {
                            Type = "boolean",
                            Description = "Optional. If true, replaces all existing holiday ranges. Default is false (always merge/append)."
                        }
                    },
                    Required = new List<string> { "holidayRanges" }
                }
            }
        };
    }
}
