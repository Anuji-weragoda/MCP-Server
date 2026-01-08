import http from 'k6/http';
import { check, sleep } from 'k6';

export let options = {
  stages: [
    { duration: '30s', target: 10 },   // Ramp up to 10 users
    { duration: '1m30s', target: 50 }, // Stay at 50 users
    { duration: '30s', target: 0 },    // Ramp down
  ],
};

export default function () {
  // Test meeting finder
  const res = http.post(
    'http://TimeZoneMCPServer-env-env.eba-5rpmhejc.us-east-1.elasticbeanstalk.com/mcp/execute',
    JSON.stringify({
      tool: 'find_meeting_windows',
      parameters: {
        participants: [
          { timezoneId: 'America/New_York', countryCode: 'US' },
          { timezoneId: 'Asia/Colombo', countryCode: 'LK' }
        ],
        date: '2026-01-06'
      }
    }),
    { headers: { 'X-API-Key': 'dev-api-key-12345', 'Content-Type': 'application/json' } }
  );
  
  check(res, { 'status is 200': (r) => r.status === 200 });
  sleep(1);
}