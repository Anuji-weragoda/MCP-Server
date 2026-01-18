#!/usr/bin/env node

/**
 * MCP Server for Holiday Management
 * Allows Claude Desktop to update Lambda holidays via natural language prompts
 */

import { LambdaClient, UpdateFunctionConfigurationCommand, GetFunctionCommand } from "@aws-sdk/client-lambda";
import * as readline from "readline";

const client = new LambdaClient({ region: "ap-south-1" });
const LAMBDA_FUNCTION = "TimeZone-MCP-Server-MCPServerFunction-6PlJmV1xfKsz";

/**
 * MCP Server Tool Definitions
 */
const tools = [
    {
        name: "add_holiday",
        description: "Add a new holiday period for a specific country. Supports date ranges with timezone information.",
        inputSchema: {
            type: "object",
            properties: {
                country_code: {
                    type: "string",
                    description: "Country code (e.g., UK, US, AU, NZ, LK)",
                    minLength: 2,
                    maxLength: 2
                },
                start_date: {
                    type: "string",
                    description: "Start date and time (ISO 8601 format with timezone, e.g., 2026-02-14T00:00+00:00)"
                },
                end_date: {
                    type: "string",
                    description: "End date and time (ISO 8601 format with timezone, e.g., 2026-02-16T23:59+00:00)"
                }
            },
            required: ["country_code", "start_date", "end_date"]
        }
    },
    {
        name: "replace_holidays",
        description: "Replace all holidays for a country with a single new period.",
        inputSchema: {
            type: "object",
            properties: {
                country_code: {
                    type: "string",
                    description: "Country code (e.g., UK, US, AU, NZ, LK)",
                    minLength: 2,
                    maxLength: 2
                },
                start_date: {
                    type: "string",
                    description: "Start date and time (ISO 8601 format with timezone)"
                },
                end_date: {
                    type: "string",
                    description: "End date and time (ISO 8601 format with timezone)"
                }
            },
            required: ["country_code", "start_date", "end_date"]
        }
    },
    {
        name: "view_holidays",
        description: "View all current holidays configured in the Lambda function",
        inputSchema: {
            type: "object",
            properties: {}
        }
    }
];

/**
 * Add a new holiday for a country
 */
async function addHoliday(countryCode, startDate, endDate) {
    console.error(`[INFO] Adding holiday for ${countryCode}: ${startDate} to ${endDate}`);
    
    const getCmd = new GetFunctionCommand({ FunctionName: LAMBDA_FUNCTION });
    const config = await client.send(getCmd);
    const envVars = config.Configuration.Environment?.Variables || {};

    let holidays = {};
    if (envVars.HOLIDAYS) {
        try {
            holidays = JSON.parse(envVars.HOLIDAYS);
        } catch (e) {
            console.error(`[WARN] Could not parse existing HOLIDAYS`);
        }
    }

    const country = countryCode.toUpperCase();
    if (!holidays[country]) holidays[country] = [];
    holidays[country].push({ start: startDate, end: endDate });

    const updateCmd = new UpdateFunctionConfigurationCommand({
        FunctionName: LAMBDA_FUNCTION,
        Environment: { Variables: { ...envVars, HOLIDAYS: JSON.stringify(holidays) } }
    });

    await client.send(updateCmd);
    
    return {
        success: true,
        message: `Added holiday for ${country}`,
        details: {
            country: country,
            start: startDate,
            end: endDate,
            updated_holidays: holidays[country]
        }
    };
}

/**
 * Replace all holidays for a country
 */
async function replaceHolidays(countryCode, startDate, endDate) {
    console.error(`[INFO] Replacing holidays for ${countryCode}`);
    
    const getCmd = new GetFunctionCommand({ FunctionName: LAMBDA_FUNCTION });
    const config = await client.send(getCmd);
    const envVars = config.Configuration.Environment?.Variables || {};

    let holidays = {};
    if (envVars.HOLIDAYS) {
        try {
            holidays = JSON.parse(envVars.HOLIDAYS);
        } catch (e) {
            console.error(`[WARN] Could not parse existing HOLIDAYS`);
        }
    }

    const country = countryCode.toUpperCase();
    holidays[country] = [{ start: startDate, end: endDate }];

    const updateCmd = new UpdateFunctionConfigurationCommand({
        FunctionName: LAMBDA_FUNCTION,
        Environment: { Variables: { ...envVars, HOLIDAYS: JSON.stringify(holidays) } }
    });

    await client.send(updateCmd);
    
    return {
        success: true,
        message: `Replaced all holidays for ${country}`,
        details: {
            country: country,
            start: startDate,
            end: endDate,
            all_holidays: holidays
        }
    };
}

/**
 * View current holidays in Lambda
 */
async function viewHolidays() {
    console.error(`[INFO] Fetching current holidays`);
    
    const getCmd = new GetFunctionCommand({ FunctionName: LAMBDA_FUNCTION });
    const config = await client.send(getCmd);
    const envVars = config.Configuration.Environment?.Variables || {};

    let holidays = {};
    if (envVars.HOLIDAYS) {
        try {
            holidays = JSON.parse(envVars.HOLIDAYS);
        } catch (e) {
            return {
                success: false,
                error: "Could not parse existing HOLIDAYS",
                details: {}
            };
        }
    }

    return {
        success: true,
        message: "Current holidays retrieved",
        details: holidays
    };
}

/**
 * Handle MCP request
 */
async function handleRequest(request) {
    try {
        if (request.method === "initialize") {
            return {
                protocolVersion: "2024-11-05",
                capabilities: { tools: {} },
                serverInfo: {
                    name: "holiday-manager",
                    version: "1.0.0"
                }
            };
        }

        if (request.method === "tools/list") {
            return { tools };
        }

        if (request.method === "tools/call") {
            const toolName = request.params.name;
            const args = request.params.arguments;

            if (toolName === "add_holiday") {
                return await addHoliday(
                    args.country_code,
                    args.start_date,
                    args.end_date
                );
            }

            if (toolName === "replace_holidays") {
                return await replaceHolidays(
                    args.country_code,
                    args.start_date,
                    args.end_date
                );
            }

            if (toolName === "view_holidays") {
                return await viewHolidays();
            }

            return {
                success: false,
                error: `Unknown tool: ${toolName}`
            };
        }

        return {
            success: false,
            error: `Unknown method: ${request.method}`
        };
    } catch (error) {
        console.error(`[ERROR] ${error.message}`);
        return {
            success: false,
            error: error.message
        };
    }
}

/**
 * Main MCP Server
 */
const rl = readline.createInterface({
    input: process.stdin,
    output: process.stdout,
    terminal: false
});

rl.on("line", async (line) => {
    try {
        const request = JSON.parse(line);
        const response = await handleRequest(request);
        
        const jsonRpcResponse = {
            jsonrpc: "2.0",
            id: request.id,
            result: response
        };

        console.log(JSON.stringify(jsonRpcResponse));
    } catch (error) {
        console.error(`[ERROR] Failed to process request: ${error.message}`);
        console.log(JSON.stringify({
            jsonrpc: "2.0",
            id: null,
            error: {
                code: -32603,
                message: error.message
            }
        }));
    }
});

rl.on("close", () => {
    process.exit(0);
});

console.error("[INFO] Holiday Manager MCP Server started");
console.error("[INFO] Listening for requests from Claude Desktop...");
