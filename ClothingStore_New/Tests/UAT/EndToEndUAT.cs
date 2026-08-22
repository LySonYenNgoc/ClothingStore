using Microsoft.Playwright;
using System.Text.RegularExpressions;
using Xunit;

namespace ClothingStore.UAT;

public class EndToEndUAT
{
    private readonly string _baseUrl = "https://localhost:5032";

    [Fact]
    public async Task Customer_Full_Flow_Test()
    {
        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = true });
        var context = await browser.NewContextAsync(new BrowserNewContextOptions { IgnoreHTTPSErrors = true });
        var page = await context.NewPageAsync();

        var testId = Guid.NewGuid().ToString("N")[..8];
        var testEmail = $"test{testId}@example.com";
        var username = $"user{testId}";
        var phone = $"09{new Random().Next(10000000, 99999999)}";

        // 1. Register
        await page.GotoAsync($"{_baseUrl}/Account/Register");
        await page.FillAsync("input[name='FullName']", "Test User");
        await page.FillAsync("input[name='Email']", testEmail);
        await page.FillAsync("input[name='Phone']", phone);
        await page.FillAsync("input[name='UserName']", username);
        await page.FillAsync("input[name='Password']", "Test@123");
        await page.FillAsync("input[name='ConfirmPassword']", "Test@123");
        await page.CheckAsync("input[name='AcceptTerms']");
        try 
        {
            await page.ClickAsync("button[type='submit']");

            // Wait for redirect to Login
            await page.WaitForURLAsync(new Regex("/Account/Login"), new PageWaitForURLOptions { Timeout = 10000 });
        }
        catch (Exception)
        {
            await page.ScreenshotAsync(new PageScreenshotOptions { Path = "register_fail.png" });
            throw;
        }

        // 2. Login
        await page.FillAsync("input[name='UsernameOrEmail']", testEmail);
        await page.FillAsync("input[name='Password']", "Test@123");
        await page.ClickAsync("button[type='submit']");

        // Wait for redirect to Home
        await page.WaitForURLAsync(new Regex("/$|Home"), new PageWaitForURLOptions { Timeout = 10000 });

        // 3. Browse Product
        await page.GotoAsync($"{_baseUrl}/");
        await page.ClickAsync("article[data-purpose='product-item'] >> nth=0");

        // 4. Add to Cart
        await page.ClickAsync("button:has-text('Thêm vào giỏ')");
        await Task.Delay(2000); // Allow ajax to add to cart

        // 5. Checkout
        await page.GotoAsync($"{_baseUrl}/Checkout");

        // Fill Shipping Info
        await page.FillAsync("input[id='fullName']", "Test User");
        await page.FillAsync("input[id='phone']", "0901234567");
        await page.FillAsync("input[id='email']", testEmail);
        await page.FillAsync("input[id='streetDetail']", "123 Test Street");
        
        await page.SelectOptionAsync("select[id='provinceId']", new SelectOptionValue { Index = 1 });
        await Task.Delay(1000);
        await page.SelectOptionAsync("select[id='districtId']", new SelectOptionValue { Index = 1 });
        await Task.Delay(1000);
        await page.SelectOptionAsync("select[id='wardId']", new SelectOptionValue { Index = 1 });

        // Select VNPay
        await page.ClickAsync("input[value='VNPay']");

        // Submit order
        await page.ClickAsync("button:has-text('Thanh toán')");

        // Wait for redirect to Payment info or VNPay Sandbox directly
        await page.WaitForURLAsync(new Regex("sandbox.vnpayment.vn|PaymentPending"), new PageWaitForURLOptions { Timeout = 15000 });

        // Verify Redirect
        Assert.True(page.Url.Contains("vnpayment.vn") || page.Url.Contains("PaymentPending"));

        if (page.Url.Contains("PaymentPending"))
        {
            await page.ClickAsync("a:has-text('Thanh toán qua')");
            await page.WaitForURLAsync(new Regex("sandbox.vnpayment.vn"), new PageWaitForURLOptions { Timeout = 10000 });
            Assert.Contains("sandbox.vnpayment.vn", page.Url);
        }

        // 6. Order History
        await page.GotoAsync($"{_baseUrl}/CustomerAccount/Orders");
        var hasOrders = await page.IsVisibleAsync("table");
        Assert.True(hasOrders, "Expected to see orders table in history.");
    }
}
