import http from 'k6/http';
import { check, sleep } from 'k6';

export const options = {
  stages: [
    { duration: '1m', target: 50 },
    { duration: '3m', target: 200 },
    { duration: '1m', target: 0 },
  ],
  thresholds: {
    http_req_duration: ['p(95)<500', 'p(99)<1000'],
  },
};

const BASE_URL = 'https://localhost:5032';

export default function () {
  // Simulate Adding to Cart
  let res = http.post(`${BASE_URL}/Cart/Add`, {
    variantId: '1',
    quantity: '1'
  });
  
  check(res, {
    'cart add status 200': (r) => r.status === 200,
  });

  // Extract Session Cookie
  let jar = http.cookieJar();
  
  // Checkout
  let checkoutRes = http.post(`${BASE_URL}/Checkout/PlaceOrder`, {
    FullName: 'Test User',
    PhoneNumber: '0123456789',
    Address: 'Test Address',
    PaymentMethod: 'COD'
  });

  check(checkoutRes, {
    'checkout status 200 or 302': (r) => r.status === 200 || r.status === 302,
  });

  sleep(1);
}
