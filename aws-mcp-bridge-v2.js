#!/usr/bin/env node

/**
 * MCP Bridge for AWS Lambda Timezone Helper API
 * Connects Claude Desktop to the deployed Lambda function
 */

import axios from 'axios';

const LAMBDA_API_URL = process.env.LAMBDA_API_URL || 'your-lambda-api-url-here';
const API_KEY = process.env.API_KEY || 'your-api-key-here';

// Log configuration on startup
console.error('[STARTUP] MCP Bridge Configuration:');
console.error(`[STARTUP] Lambda URL: ${LAMBDA_API_URL}`);
console.error(`[STARTUP] API Key Set: ${API_KEY !== 'your-api-key-here' ? 'Yes' : 'No (using default)'}`);

// MCP Protocol: Read requests from stdin, write responses to stdout
process.stdin.setEncoding('utf8');

let buffer = '';

process.stdin.on('data', async (chunk) => {
    buffer += chunk;
    
    // Process complete JSON-RPC messages
    const lines = buffer.split('\n');
    buffer = lines.pop() || ''; // Keep incomplete line in buffer
    
    for (const line of lines) {
        if (line.trim()) {
            try {
                const request = JSON.parse(line);
                await handleMCPRequest(request);
            } catch (error) {
                console.error('Error parsing request:', error.message);
            }
        }
    }
});

async function handleMCPRequest(request) {
    const { id, method, params } = request;
    
    try {
        // Log incoming request for debugging
        console.error(`[DEBUG] Received method: ${method}`);
        
        if (method === 'initialize') {
            // MCP initialization - match client protocol version
            sendResponse(id, {
                protocolVersion: params.protocolVersion || '2025-06-18',
                serverInfo: {
                    name: 'timezone-helper',
                    version: '1.0.0'
                },
                capabilities: {
                    tools: {}
                }
            });
        }
        else if (method.startsWith('notifications/')) {
            // Handle all notifications - they don't require responses
            console.error(`[DEBUG] Notification received: ${method}`);
            // Do nothing - notifications don't get responses per MCP spec
        }
        else if (method === 'tools/list') {
            // Get available tools from Lambda
            console.error(`[DEBUG] Fetching tools from: ${LAMBDA_API_URL}/mcp/tools`);
            try {
                const response = await axios.post(`${LAMBDA_API_URL}/mcp/tools`, {}, {
                    headers: { 
                        'X-API-Key': API_KEY,
                        'Content-Type': 'application/json'
                    },
                    timeout: 10000
                });
                console.error(`[DEBUG] Tools fetched successfully: ${response.data.tools?.length || 0} tools`);
                sendResponse(id, { tools: response.data.tools || [] });
            } catch (error) {
                console.error(`[ERROR] Failed to fetch tools:`, error.response?.data || error.message);
                console.error(`[ERROR] Status: ${error.response?.status}, StatusText: ${error.response?.statusText}`);
                sendError(id, -32603, `Failed to fetch tools: ${error.response?.data?.error || error.message}`);
            }
        }
        else if (method === 'tools/call') {
            // Execute tool on Lambda
            console.error(`[DEBUG] Executing tool: ${params.name}`);
            try {
                const response = await axios.post(`${LAMBDA_API_URL}/mcp/execute`, {
                    tool: params.name,
                    parameters: params.arguments
                }, {
                    headers: { 'X-API-Key': API_KEY }
                });
                console.error(`[DEBUG] Tool executed successfully`);
                
                // Unwrap Lambda response and format for MCP protocol
                const lambdaResponse = response.data;
                
                if (lambdaResponse.success) {
                    // Return result in MCP content format
                    sendResponse(id, {
                        content: [
                            {
                                type: "text",
                                text: typeof lambdaResponse.result === 'string' 
                                    ? lambdaResponse.result 
                                    : JSON.stringify(lambdaResponse.result, null, 2)
                            }
                        ]
                    });
                } else {
                    // Return error if Lambda execution failed
                    sendError(id, -32603, lambdaResponse.error || 'Tool execution failed');
                }
            } catch (error) {
                console.error(`[ERROR] Tool execution failed: ${error.message}`);
                sendError(id, -32603, `Tool execution failed: ${error.message}`);
            }
        }
        else {
            sendError(id, -32601, `Method not found: ${method}`);
        }
    } catch (error) {
        sendError(id, -32603, `Internal error: ${error.message}`);
    }
}

function sendResponse(id, result) {
    const response = {
        jsonrpc: '2.0',
        id,
        result
    };
    console.log(JSON.stringify(response));
}

function sendError(id, code, message) {
    const response = {
        jsonrpc: '2.0',
        id,
        error: { code, message }
    };
    console.log(JSON.stringify(response));
}

// Handle process termination
process.on('SIGINT', () => {
    process.exit(0);
});

process.on('SIGTERM', () => {
    process.exit(0);
});
