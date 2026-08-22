import http from 'k6/http';
import { check, sleep } from 'k6';

export const options = {
  stages: [
    { duration: '30s', target: 500 }, // Sudden burst of webhooks
    { duration: '1m', target: 1000 },
    { duration: '10s', target: 0 },
  ],
  thresholds: {
    http_req_duration: ['p(95)<500', 'p(99)<1000'],
  },
};

const BASE_URL = 'https://localhost:5032';

export default function () {
  const payload = JSON.stringify({
    partnerCode: "MOMO",
    orderId: `ORDER_${Math.floor(Math.random() * 10000)}`,
    requestId: "REQ123",
    amount: 100000,
    orderInfo: "Thanh toan don hang",
    orderType: "momo_wallet",
    transId: `TRANS_${Math.floor(Math.random() * 1000000)}`,
    resultCode: 0,
    message: "Success",
    payType: "qr",
    responseTime: Date.now(),
    extraData: "",
    signature: "MOCK_SIGNATURE" // Needs real calculation if testing actual signature verification
  });

  const params = {
    headers: {
      'Content-Type': 'application/json',
    },
  };

  // The endpoint might return 400 if signature fails, but we are testing concurrency and rate limits
  const res = http.post(`${BASE_URL}/api/payment/momo_ipn`, payload, params);

  check(res, {
    'status is 200 or 400 (validation)': (r) => r.status === 200 || r.status === 400,
    'not rate limited': (r) => r.status !== 429,
  });

  sleep(0.1);
}
