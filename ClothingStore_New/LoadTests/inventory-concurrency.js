import http from 'k6/http';
import { check, sleep } from 'k6';

export const options = {
  scenarios: {
    inventory_attack: {
      executor: 'shared-iterations',
      vus: 100, // 100 virtual users
      iterations: 100, // each user attempts once exactly at the same time
      maxDuration: '10s',
    },
  },
};

const BASE_URL = 'https://localhost:5032';

export default function () {
  // All 100 VUs try to checkout the exact same product variant at the exact same moment
  // Assuming VariantId=2 has AvailableStock=1
  
  // 1. Add to cart
  http.post(`${BASE_URL}/Cart/Add`, {
    variantId: '2',
    quantity: '1'
  });

  // 2. Place Order
  let res = http.post(`${BASE_URL}/Checkout/PlaceOrder`, {
    FullName: 'Concurrency Attacker',
    PhoneNumber: '0999999999',
    Address: 'Hackersville',
    PaymentMethod: 'COD'
  });

  // We expect most of these to fail or return 409 Conflict/Redirect back to cart with Out of Stock error
  // But NEVER should more than 1 succeed.
  check(res, {
    'request completed': (r) => r.status !== 500, // 500 means unhandled exception (DbUpdateConcurrencyException should be handled)
  });
}
