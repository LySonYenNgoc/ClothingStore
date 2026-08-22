import http from 'k6/http';
import { check, sleep } from 'k6';

export const options = {
  stages: [
    { duration: '5s', target: 50 },
    { duration: '5s', target: 100 },
  ],
  thresholds: {
    http_req_duration: ['p(95)<500', 'p(99)<1000'], // 95% of requests must complete below 500ms
    http_req_failed: ['rate<0.01'], // http errors should be less than 1%
  },
};

const BASE_URL = 'https://localhost:5032';

export default function () {
  const res = http.get(`${BASE_URL}/`);
  
  check(res, {
    'is status 200': (r) => r.status === 200,
    'verify homepage content': (r) => r.body.includes('Sản phẩm mới'),
  });

  // Browse category
  const catRes = http.get(`${BASE_URL}/Category/1`);
  check(catRes, {
    'is category 200': (r) => r.status === 200,
  });

  // View product detail
  const prodRes = http.get(`${BASE_URL}/Product/1`);
  check(prodRes, {
    'is product detail 200': (r) => r.status === 200,
  });

  sleep(1);
}
