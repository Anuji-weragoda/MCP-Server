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
            }
        };
    }
}
