import { LambdaClient, UpdateFunctionConfigurationCommand, GetFunctionCommand } from "@aws-sdk/client-lambda";

// AWS Lambda client
const client = new LambdaClient({ region: "ap-south-1" });

/**
 * Update holiday in Lambda environment variable based on a "command" string
 * Supports multiple formats:
 * - "Add holiday for UK: start 2026-02-14T00:00+13:00, end 2026-02-16T23:59+13:00"
 * - "Add UK holidays: 2026-02-14 to 2026-02-16, 2026-03-10 to 2026-03-12"
 * - "Replace UK with: start 2026-12-25T00:00+13:00, end 2026-12-28T07:00+13:00"
 */
async function updateHoliday(command) {
    console.log(`\n📋 Processing command: "${command}"`);

    // 1. Get current Lambda environment
    const lambdaName = "MCPServerFunction"; // your Lambda name
    console.log(`\n🔍 Fetching current configuration for Lambda: ${lambdaName}`);
    
    const getCmd = new GetFunctionCommand({ FunctionName: lambdaName });
    const lambdaConfig = await client.send(getCmd);
    const envVars = lambdaConfig.Configuration.Environment?.Variables || {};

    // 2. Parse existing HOLIDAYS
    let holidays = {};
    if (envVars.HOLIDAYS) {
        try {
            holidays = JSON.parse(envVars.HOLIDAYS);
            console.log(`✓ Current holidays loaded (${Object.keys(holidays).length} countries)`);
        } catch (e) {
            console.log("⚠️  Could not parse existing HOLIDAYS, starting fresh");
        }
    }

    // 3. Parse command and update holidays
    const addMatch = command.match(/Add holiday for (\w+): start ([^,]+), end ([^\s]+)/i);
    const replaceMatch = command.match(/Replace (\w+) with: start ([^,]+), end ([^\s]+)/i);
    const multiMatch = command.match(/Add (\w+) holidays: (.+)/i);

    let updated = false;

    if (addMatch) {
        const country = addMatch[1].toUpperCase();
        const start = addMatch[2].trim();
        const end = addMatch[3].trim();

        if (!holidays[country]) holidays[country] = [];
        holidays[country].push({ start, end });
        console.log(`✓ Added holiday for ${country}`);
        updated = true;
    } else if (replaceMatch) {
        const country = replaceMatch[1].toUpperCase();
        const start = replaceMatch[2].trim();
        const end = replaceMatch[3].trim();

        holidays[country] = [{ start, end }];
        console.log(`✓ Replaced all holidays for ${country}`);
        updated = true;
    } else if (multiMatch) {
        const country = multiMatch[1].toUpperCase();
        const entries = multiMatch[2].split(", ").map(e => e.trim());
        
        holidays[country] = [];
        entries.forEach(entry => {
            const [start, , end] = entry.split(" ");
            if (start && end) {
                holidays[country].push({ start, end });
            }
        });
        console.log(`✓ Added ${entries.length} holiday periods for ${country}`);
        updated = true;
    } else {
        console.log("❌ Command not recognized. Supported formats:");
        console.log('  - "Add holiday for UK: start 2026-02-14T00:00+13:00, end 2026-02-16T23:59+13:00"');
        console.log('  - "Replace UK with: start 2026-12-25T00:00+13:00, end 2026-12-28T07:00+13:00"');
        console.log('  - "Add UK holidays: 2026-02-14 to 2026-02-16, 2026-03-10 to 2026-03-12"');
        return;
    }

    if (!updated) {
        console.log("⚠️  No changes made");
        return;
    }

    // 4. Update Lambda environment
    console.log(`\n🚀 Updating Lambda environment variable HOLIDAYS...`);
    const updateCmd = new UpdateFunctionConfigurationCommand({
        FunctionName: lambdaName,
        Environment: { Variables: { ...envVars, HOLIDAYS: JSON.stringify(holidays) } }
    });

    try {
        await client.send(updateCmd);
        console.log(`✓ Lambda environment updated successfully!`);
        console.log(`\n📊 Updated holidays structure:`);
        console.log(JSON.stringify(holidays, null, 2));
        console.log(`\n⚠️  Note: Lambda function will be updated in ~30 seconds. New requests will use updated holidays.`);
    } catch (error) {
        console.error(`❌ Error updating Lambda:`, error.message);
    }
}

/**
 * View current holidays in Lambda
 */
async function viewCurrentHolidays() {
    const lambdaName = "MCPServerFunction";
    console.log(`\n Fetching current holidays from Lambda: ${lambdaName}\n`);
    
    try {
        const getCmd = new GetFunctionCommand({ FunctionName: lambdaName });
        const lambdaConfig = await client.send(getCmd);
        const envVars = lambdaConfig.Configuration.Environment?.Variables || {};

        if (envVars.HOLIDAYS) {
            const holidays = JSON.parse(envVars.HOLIDAYS);
            console.log("Current Holidays:");
            console.log(JSON.stringify(holidays, null, 2));
        } else {
            console.log("No HOLIDAYS environment variable found");
        }
    } catch (error) {
        console.error(`❌ Error fetching holidays:`, error.message);
    }
}

// ==================== EXAMPLES ====================

console.log("=".repeat(60));
console.log("🎯 MCP Server Holiday Update Examples");
console.log("=".repeat(60));

// Example 1: Add a single holiday range for UK
console.log("\n📌 Example 1: Add single holiday for UK (Valentine's week)");
await updateHoliday("Add holiday for UK: start 2026-02-14T00:00+00:00, end 2026-02-16T23:59+00:00");

// Example 2: Replace all UK holidays with Christmas period
console.log("\n📌 Example 2: Replace UK holidays with Christmas period");
await updateHoliday("Replace UK with: start 2026-12-25T00:00+00:00, end 2026-12-28T23:59+00:00");

// Example 3: Add multiple holiday periods for US
console.log("\n📌 Example 3: Add multiple holiday periods for US");
await updateHoliday("Add US holidays: 2026-07-03 to 2026-07-05, 2026-11-23 to 2026-11-27");

// Example 4: View current holidays
console.log("\n📌 Example 4: View current holidays");
await viewCurrentHolidays();
