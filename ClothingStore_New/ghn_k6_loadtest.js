import http from 'k6/http';
import { check, sleep } from 'k6';

export const options = {
    scenarios: {
        shipping_fee: {
            executor: 'constant-vus',
            vus: 50,
            duration: '10s',
            exec: 'shippingFeeTest',
        },
        tracking: {
            executor: 'constant-vus',
            vus: 50,
            duration: '10s',
            exec: 'trackingTest',
        },
        webhooks: {
            executor: 'shared-iterations',
            vus: 50,
            iterations: 100,
            exec: 'webhookTest',
        }
    },
    thresholds: {
        http_req_duration: ['p(95)<500'], // P95 < 500ms
        http_req_failed: ['rate<0.01'],   // Error rate < 1%
    },
};

export function shippingFeeTest() {
    const res = http.post('http://localhost:5000/api/shipping/fee', JSON.stringify({
        districtId: 1454,
        wardCode: "21211",
        weightInGrams: 500
    }), { headers: { 'Content-Type': 'application/json' } });
    
    check(res, { 'status was 200': (r) => r.status === 200 });
    sleep(1);
}

export function trackingTest() {
    const res = http.get('http://localhost:5000/admin/shipments/sync?trackingCode=MOCK1234');
    check(res, { 'status is OK': (r) => r.status === 200 });
    sleep(1);
}

export function webhookTest() {
    const payload = JSON.stringify({
        OrderCode: "TEST-WEBHOOK-DUP",
        Status: "delivered",
        Time: new Date().toISOString()
    });
    
    const res = http.post('http://localhost:5000/api/webhooks/ghn', payload, {
        headers: { 
            'Content-Type': 'application/json',
            'Token': 'ab570c87-6d71-11f1-8714-1a61dc557a71'
        }
    });
    
    check(res, { 'status is 200': (r) => r.status === 200 });
}
