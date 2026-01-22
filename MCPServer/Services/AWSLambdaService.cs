using Amazon.Lambda;
using Amazon.Lambda.Model;
using System.Text.Json;
using MCPServer.Models;

namespace MCPServer.Services;

public interface IAWSLambdaService
{
    Task<List<Holiday>> GetCurrentHolidays(string? countryCode = null);
    Task<bool> UpdateHolidays(List<HolidayUpdateDto> holidays, bool replace = false);
    Task<bool> UpdateHolidayRanges(Dictionary<string, List<HolidayRangeDto>> holidayRanges, bool replace = false);
}

public class AWSLambdaService : IAWSLambdaService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<AWSLambdaService> _logger;
    private readonly HolidayConfiguration _holidayConfiguration;
    private readonly IAmazonLambda _lambdaClient;
    private readonly string _functionName;

    public AWSLambdaService(
        IConfiguration configuration, 
        ILogger<AWSLambdaService> logger,
        HolidayConfiguration holidayConfiguration)
    {
        _configuration = configuration;
        _logger = logger;
        _holidayConfiguration = holidayConfiguration;

        var accessKeyId = _configuration["AWS:AccessKeyId"];
        var secretAccessKey = _configuration["AWS:SecretAccessKey"];
        var region = _configuration["AWS:Region"] ?? "ap-south-1";
        _functionName = _configuration["AWS:LambdaFunctionName"] ?? "";

        if (string.IsNullOrEmpty(accessKeyId) || string.IsNullOrEmpty(secretAccessKey))
        {
            _logger.LogWarning("AWS credentials not configured in appsettings.json");
        }

        var awsCredentials = new Amazon.Runtime.BasicAWSCredentials(accessKeyId, secretAccessKey);
        var regionEndpoint = Amazon.RegionEndpoint.GetBySystemName(region);
        _lambdaClient = new AmazonLambdaClient(awsCredentials, regionEndpoint);
    }

    public Task<List<Holiday>> GetCurrentHolidays(string? countryCode = null)
    {
        try
        {
            var allHolidays = _holidayConfiguration.GetHolidays();
            
            _logger.LogInformation("GetCurrentHolidays called. CountryCode filter: {CountryCode}, Total holidays loaded: {Total}", 
                countryCode ?? "NULL (all countries)", allHolidays.Count);
            
            if (allHolidays.Count > 0)
            {
                var countriesInData = string.Join(", ", allHolidays.Select(h => h.CountryCode).Distinct());
                _logger.LogInformation("Countries in loaded holidays: {Countries}", countriesInData);
                
                var sampleHolidays = allHolidays.Take(5).Select(h => 
                    $"{h.Date:yyyy-MM-dd} {h.Name} ({h.CountryCode})");
                _logger.LogInformation("Sample holidays (first 5): {Samples}", string.Join("; ", sampleHolidays));
            }

            if (!string.IsNullOrEmpty(countryCode))
            {
                var filtered = allHolidays
                    .Where(h => h.CountryCode.Equals(countryCode, StringComparison.OrdinalIgnoreCase))
                    .OrderBy(h => h.Date)
                    .ToList();
                
                _logger.LogInformation("Filtered to country '{CountryCode}': {Count} holidays found", countryCode, filtered.Count);
                
                return Task.FromResult(filtered);
            }

            return Task.FromResult(allHolidays.OrderBy(h => h.CountryCode).ThenBy(h => h.Date).ToList());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get current holidays");
            throw;
        }
    }

    public async Task<bool> UpdateHolidays(List<HolidayUpdateDto> holidays, bool replace = false)
    {
        try
        {
            if (string.IsNullOrEmpty(_functionName))
            {
                throw new InvalidOperationException("Lambda function name not configured. Set AWS:LambdaFunctionName in appsettings.json");
            }

            List<HolidayUpdateDto> finalHolidays;

            if (replace)
            {
                // Replace all holidays
                finalHolidays = holidays;
                _logger.LogInformation("Replacing all holidays with {Count} new entries", holidays.Count);
            }
            else
            {
                // Merge with existing holidays
                var existingHolidays = _holidayConfiguration.GetHolidays();
                var existingDtos = existingHolidays.Select(h => new HolidayUpdateDto
                {
                    Date = h.Date.ToString("yyyy-MM-dd"),
                    Name = h.Name,
                    CountryCode = h.CountryCode
                }).ToList();

                // Create a dictionary to track unique holidays by date+country
                var holidayDict = new Dictionary<string, HolidayUpdateDto>();
                
                // Add existing holidays first
                foreach (var holiday in existingDtos)
                {
                    var key = $"{holiday.CountryCode}:{holiday.Date}";
                    holidayDict[key] = holiday;
                }

                // Overlay new holidays (will replace if same date+country)
                foreach (var holiday in holidays)
                {
                    var key = $"{holiday.CountryCode}:{holiday.Date}";
                    holidayDict[key] = holiday;
                }

                finalHolidays = holidayDict.Values.ToList();
                _logger.LogInformation("Merging {NewCount} new holidays with {ExistingCount} existing, total: {TotalCount}", 
                    holidays.Count, existingHolidays.Count, finalHolidays.Count);
            }

            // Convert to JSON array format
            var holidaysJson = JsonSerializer.Serialize(finalHolidays, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                WriteIndented = false
            });

            _logger.LogInformation("Updating Lambda function {FunctionName} with holidays JSON (length: {Length})", 
                _functionName, holidaysJson.Length);

            // Get current Lambda configuration
            var getConfigRequest = new GetFunctionConfigurationRequest
            {
                FunctionName = _functionName
            };

            var currentConfig = await _lambdaClient.GetFunctionConfigurationAsync(getConfigRequest);

            // Update environment variables
            var envVars = currentConfig.Environment?.Variables ?? new Dictionary<string, string>();
            envVars["HOLIDAYS"] = holidaysJson;

            var updateRequest = new UpdateFunctionConfigurationRequest
            {
                FunctionName = _functionName,
                Environment = new Amazon.Lambda.Model.Environment
                {
                    Variables = envVars
                }
            };

            var response = await _lambdaClient.UpdateFunctionConfigurationAsync(updateRequest);

            _logger.LogInformation("Successfully updated Lambda environment. Status: {Status}", response.State);

            // Clear local cache so next request will reload
            _holidayConfiguration.ClearCache();

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update holidays in Lambda");
            throw;
        }
    }

    public async Task<bool> UpdateHolidayRanges(Dictionary<string, List<HolidayRangeDto>> holidayRanges, bool replace = false)
    {
        try
        {
            if (string.IsNullOrEmpty(_functionName))
            {
                throw new InvalidOperationException("Lambda function name not configured. Set AWS:LambdaFunctionName in appsettings.json");
            }

            Dictionary<string, List<HolidayRangeDto>> finalRanges;

            if (replace)
            {
                // Replace all holiday ranges
                finalRanges = holidayRanges;
                _logger.LogInformation("Replacing all holiday ranges with {Count} countries", holidayRanges.Count);
            }
            else
            {
                // Merge with existing ranges - read from Lambda
                finalRanges = new Dictionary<string, List<HolidayRangeDto>>();

                // Get current Lambda configuration to read existing HOLIDAYS
                var lambdaConfigRequest = new GetFunctionConfigurationRequest
                {
                    FunctionName = _functionName
                };
                var lambdaConfig = await _lambdaClient.GetFunctionConfigurationAsync(lambdaConfigRequest);
                var currentHolidaysJson = lambdaConfig.Environment?.Variables?.GetValueOrDefault("HOLIDAYS");

                // Try to parse existing as new format
                if (!string.IsNullOrEmpty(currentHolidaysJson))
                {
                    try
                    {
                        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                        var existing = JsonSerializer.Deserialize<Dictionary<string, List<HolidayRangeDto>>>(currentHolidaysJson, options);
                        if (existing != null)
                        {
                            foreach (var kvp in existing)
                            {
                                finalRanges[kvp.Key] = new List<HolidayRangeDto>(kvp.Value);
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Could not parse existing HOLIDAYS as date range format, starting fresh");
                    }
                }

                // Append new ranges (not replace - add to existing list per country)
                foreach (var kvp in holidayRanges)
                {
                    if (finalRanges.ContainsKey(kvp.Key))
                    {
                        // Append to existing country holidays
                        finalRanges[kvp.Key].AddRange(kvp.Value);
                        _logger.LogInformation("Appending {Count} holiday ranges to existing {Country} holidays", kvp.Value.Count, kvp.Key);
                    }
                    else
                    {
                        // New country, add all ranges
                        finalRanges[kvp.Key] = kvp.Value;
                        _logger.LogInformation("Adding {Count} holiday ranges for new country {Country}", kvp.Value.Count, kvp.Key);
                    }
                }

                _logger.LogInformation("Merging holiday ranges. Total countries: {Count}", finalRanges.Count);
            }

            // Convert to JSON
            var holidaysJson = JsonSerializer.Serialize(finalRanges, new JsonSerializerOptions
            {
                WriteIndented = false
            });

            _logger.LogInformation("Updating Lambda function {FunctionName} with holiday ranges JSON (length: {Length})", 
                _functionName, holidaysJson.Length);

            // Get current Lambda configuration
            var getConfigRequest = new GetFunctionConfigurationRequest
            {
                FunctionName = _functionName
            };

            var currentConfig = await _lambdaClient.GetFunctionConfigurationAsync(getConfigRequest);

            // Update environment variables
            var envVars = currentConfig.Environment?.Variables ?? new Dictionary<string, string>();
            envVars["HOLIDAYS"] = holidaysJson;

            var updateRequest = new UpdateFunctionConfigurationRequest
            {
                FunctionName = _functionName,
                Environment = new Amazon.Lambda.Model.Environment
                {
                    Variables = envVars
                }
            };

            var response = await _lambdaClient.UpdateFunctionConfigurationAsync(updateRequest);

            _logger.LogInformation("Successfully updated Lambda environment with date ranges. Status: {Status}", response.State);

            // Clear local cache so next request will reload
            _holidayConfiguration.ClearCache();

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update holiday ranges in Lambda");
            throw;
        }
    }
}

public class HolidayUpdateDto
{
    public string Date { get; set; } = "";
    public string Name { get; set; } = "";
    public string CountryCode { get; set; } = "US";
}

public class HolidayRangeDto
{
    public string Start { get; set; } = "";
    public string End { get; set; } = "";
}
