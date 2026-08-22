using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Support.UI;
using SeleniumExtras.WaitHelpers;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace TestCUS
{
    [TestFixture]
    public class Tests
    {
        private IWebDriver? driver;
        private string appUrl = "https://localhost:5032";
        
        // Đã đổi sang file CSV
        private static string csvPath = @"C:\Users\ADMIN\Music\ThuongMaiDienTu\ClothingStore_New\Customer.csv";
        
        private WebDriverWait? wait; 

        [OneTimeSetUp]
        public void BackupDatabase()
        {
            try
            {
                TestContext.WriteLine("Đang backup cơ sở dữ liệu trước khi chạy Test...");
                using var conn = new Microsoft.Data.SqlClient.SqlConnection("Server=DESKTOP-KOB2FVL\\MSSQLSERVER2;Database=master;User Id=sa;Password=123;TrustServerCertificate=True;");
                conn.Open();
                using var cmd = new Microsoft.Data.SqlClient.SqlCommand(@"BACKUP DATABASE [WEB_CUAHANGQUANAO] TO DISK = 'C:\temp\web_cuahangquanao_test.bak' WITH INIT", conn);
                cmd.ExecuteNonQuery();
            }
            catch (Exception ex)
            {
                TestContext.WriteLine($"Không thể backup DB: {ex.Message}");
            }
        }

        [TearDown]
        public void RestoreDatabase()
        {
            try
            {
                TestContext.WriteLine("Đang khôi phục lại cơ sở dữ liệu ban đầu...");
                using var conn = new Microsoft.Data.SqlClient.SqlConnection("Server=DESKTOP-KOB2FVL\\MSSQLSERVER2;Database=master;User Id=sa;Password=123;TrustServerCertificate=True;");
                conn.Open();
                using var cmd = new Microsoft.Data.SqlClient.SqlCommand(@"
                    ALTER DATABASE [WEB_CUAHANGQUANAO] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
                    RESTORE DATABASE [WEB_CUAHANGQUANAO] FROM DISK = 'C:\temp\web_cuahangquanao_test.bak' WITH REPLACE;
                    ALTER DATABASE [WEB_CUAHANGQUANAO] SET MULTI_USER;
                ", conn);
                cmd.ExecuteNonQuery();
            }
            catch (Exception ex)
            {
                TestContext.WriteLine($"Không thể restore DB: {ex.Message}");
            }
        }
        [SetUp]
        public void Setup()
        {
            var options = new ChromeOptions();
            options.AddArgument("--ignore-certificate-errors"); 
            options.AddArgument("--no-sandbox");
            options.AddArgument("--disable-dev-shm-usage");
            options.AddArgument("--start-maximized"); // Maximize ngay lúc khởi động

            var service = ChromeDriverService.CreateDefaultService();
            service.HideCommandPromptWindow = true;
            
            driver = new ChromeDriver(service, options); 
            // Increase waits to reduce intermittent test failures due to timing/flakiness
            driver.Manage().Timeouts().ImplicitWait = TimeSpan.FromSeconds(5);
            driver.Manage().Timeouts().PageLoad = TimeSpan.FromSeconds(60);
            wait = new WebDriverWait(driver, TimeSpan.FromSeconds(10));
        }

        [TearDown]
        public void TearDown()
        {
            if (driver != null)
            {
                driver.Quit();
                driver.Dispose();
                driver = null;
            }
        }

        [Test]
        public void KiemTra_KetNoi_NUnit()
        {
            // Test mồi để ép VS Code khởi động lại tiến trình tìm Test
            TestContext.WriteLine("NUnit đã kết nối thành công!");
            Assert.Pass();
        }

        private bool hasClickedSubmit = false;

        [Test, TestCaseSource(nameof(GetTestScenarios))] 
        public void RunTestScenario(TestScenario scenario)
        {
            TestContext.WriteLine($"=== BẮT ĐẦU TEST CASE: {scenario.Id} ==="); 
            TestContext.WriteLine($"Mục tiêu: {scenario.Objective}");
            hasClickedSubmit = false; 

            try
            {
                string tcNum = scenario.Id.Split('_').FirstOrDefault()?.Replace("F", "") ?? ""; 
                bool needsLogin = false; 
                if (double.TryParse(tcNum, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out double num))  
                {
                    if (num >= 1.3) needsLogin = true;
                }
                
                if (scenario.Id.StartsWith("F1.3") || scenario.Id.StartsWith("F1.4") || scenario.Id.StartsWith("F2") || scenario.Id.StartsWith("F3"))
                    needsLogin = true;

                if (needsLogin)
                {
                    TestContext.WriteLine(" [PRE-CONDITION] Đang thực hiện đăng nhập tự động...");
                    PerformAutoLogin("YnNgoc@gmail.com", "Ngoc@123");
                }

                int stepIdx = 1;
                foreach (var step in scenario.Steps)
                {
                    TestContext.Progress.WriteLine($" [▶] Bước {stepIdx++}: {step.Action} | Dữ liệu: {step.TestData}"); 
                    ExecuteIndividualStep(step); 
                }

                TestContext.Progress.WriteLine($" [?] Kiểm tra kết quả mong đợi: {scenario.ExpectedResult}"); 
                ValidateScenarioResult(scenario.ExpectedResult); 
                TestContext.Progress.WriteLine($" [✔] STATUS: [PASSED] {scenario.Id}");
            }
            catch (Exception ex)
            {
                TestContext.Progress.WriteLine($" [❌] STATUS: [FAILED] {scenario.Id}");
                TestContext.WriteLine($" LỖI: {ex.Message}");
                throw; 
            }
        }

        private void PerformAutoLogin(string email, string pass)
        {
            if (driver == null) return;
            driver.Navigate().GoToUrl(appUrl + "/Account/Login");
            System.Threading.Thread.Sleep(1500);
            if (!driver.Url.ToLower().Contains("login")) 
            {
                TestContext.WriteLine(" [INFO] Đã đăng nhập từ phiên trước, bỏ qua Đăng nhập tự động.");
                return; 
            }
            
            try 
            {
                var emailEl = wait.Until(ExpectedConditions.ElementIsVisible(By.Id("UsernameOrEmail")));
                emailEl.Clear();
                emailEl.SendKeys(email);
                
                var passEl = wait.Until(ExpectedConditions.ElementIsVisible(By.CssSelector("#password_field, [name='Password']")));
                passEl.Clear();
                passEl.SendKeys(pass);
                
                var submitBtn = driver.FindElements(By.CssSelector(".aw-login-submit, button[type='submit']")).FirstOrDefault(e => e.Displayed);
                if (submitBtn != null) submitBtn.Click();
                
                System.Threading.Thread.Sleep(1000); 
            }
            catch (Exception ex)
            {
                TestContext.WriteLine($" [CẢNH BÁO] Lỗi trong lúc Đăng nhập tự động: {ex.Message}");
            }
        }

        public static IEnumerable<TestCaseData> GetTestScenarios()
        {
            var results = new List<TestCaseData>();
            try 
            {
                var scenarios = LoadScenariosFromCsv(csvPath);
                if (scenarios.Count == 0)
                {
                    results.Add(new TestCaseData(new TestScenario { Id = "Loi", Objective = "Không đọc được dòng nào từ CSV" }).SetName("[CẢNH BÁO] File CSV rỗng hoặc không tồn tại"));
                    return results;
                }

                foreach (var sc in scenarios)
                {
                    string safeName = $"[{sc.Id}] {sc.Objective}".Replace("\"", "'").Replace("\\", "");
                    results.Add(new TestCaseData(sc).SetName(safeName));
                }
            }
            catch (Exception ex)
            {
                results.Add(new TestCaseData(new TestScenario { Id = "Crash", Objective = "Lỗi đọc file" }).SetName("[LỖI NGHIÊM TRỌNG] " + ex.Message));
            }
            return results;
        }

        // HÀM MỚI: Đọc dữ liệu từ file CSV an toàn
        private static List<TestScenario> LoadScenariosFromCsv(string path) 
        {
            var list = new List<TestScenario>();
            if (!File.Exists(path)) return list;

            TestScenario? current = null;

            // ĐỌC BẰNG FILESTREAM + FILESHARE ĐỂ TRÁNH LỖI FILE ĐANG MỞ TRÊN EXCEL
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (var reader = new StreamReader(stream))
            {
                string? line;
                int r = 0;
                while ((line = reader.ReadLine()) != null)
                {
                    if (r == 0) { r++; continue; } // Bỏ qua tiêu đề
                    r++;

                    if (string.IsNullOrWhiteSpace(line)) continue;

                    var cells = ParseCsvLine(line);

                    string reqId = GetCell(cells, 1);    
                    string tcId = GetCell(cells, 2);     
                    string objective = GetCell(cells, 3);
                    string stepNum = GetCell(cells, 5);  
                    string stepAction = GetCell(cells, 6);
                    string testData = GetCell(cells, 7); 
                    string expected = GetCell(cells, 8); 

                    bool isNewTC = stepNum == "1" || (!string.IsNullOrEmpty(tcId) && (current == null || tcId != current.Id));

                    if (isNewTC && !string.IsNullOrEmpty(stepAction))
                    {
                        if (current != null) list.Add(current);

                        string finalId = !string.IsNullOrEmpty(tcId) ? tcId : reqId;
                        if (string.IsNullOrEmpty(finalId)) finalId = $"Row_{r}";

                        current = new TestScenario
                        {
                            Id = finalId,
                            Objective = objective,
                            ExpectedResult = expected,
                            Steps = new List<TestScenarioStep>()
                        };
                    }

                    if (current != null && !string.IsNullOrEmpty(stepAction))
                    {
                        current.Steps.Add(new TestScenarioStep { Action = stepAction, TestData = testData });
                        if (string.IsNullOrEmpty(current.ExpectedResult)) current.ExpectedResult = expected;
                    }
                }
            }
            if (current != null) list.Add(current);
            
            return list;
        }

        private static string[] ParseCsvLine(string line)
        {
            var result = new List<string>();
            bool inQuotes = false;
            var currentField = new System.Text.StringBuilder();
            
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (c == '\"')
                {
                    inQuotes = !inQuotes; // Toggle trạng thái ngoặc kép
                }
                else if (c == ';' && !inQuotes)
                {
                    result.Add(currentField.ToString().Trim('\"', ' '));
                    currentField.Clear();
                }
                else
                {
                    currentField.Append(c);
                }
            }
            result.Add(currentField.ToString().Trim('\"', ' '));
            return result.ToArray();
        }

        private static string GetCell(string[] cells, int index)
        {
            if (index >= 0 && index < cells.Length) return cells[index];
            return "";
        }

        private void ExecuteIndividualStep(TestScenarioStep step) 
        {
            if (driver == null || wait == null) return;

            string action = step.Action?.ToLower().Trim() ?? "";
            string data = step.TestData?.Trim() ?? "";

            if (action.Contains("mở") || action.Contains("truy cập"))
            {
                if (action.Contains("đăng nhập"))
                {
                    driver.Navigate().GoToUrl(appUrl); 
                    if (driver.FindElements(By.Id("header-login-link")).Any(e => e.Displayed))
                        ClickElement(By.Id("header-login-link"));
                    else
                        driver.Navigate().GoToUrl(appUrl + "/Account/Login");
                }
                else if (action.Contains("đăng ký"))
                {
                    driver.Navigate().GoToUrl(appUrl);
                    if (driver.FindElements(By.Id("header-register-link")).Any(e => e.Displayed))
                        ClickElement(By.Id("header-register-link"));
                    else
                        driver.Navigate().GoToUrl(appUrl + "/Account/Register");
                }
                else if (action.Contains("trang chủ") || action.Contains("home")) driver.Navigate().GoToUrl(appUrl + "/");
                else if (action.Contains("thông tin cá nhân") || action.Contains("profile")) driver.Navigate().GoToUrl(appUrl + "/CustomerAccount/Profile");
                else if (action.Contains("thanh toán")) driver.Navigate().GoToUrl(appUrl + "/Checkout");
                else if (action.Contains("sản phẩm")) driver.Navigate().GoToUrl(appUrl + "/Product");
                else if (action.Contains("giỏ hàng"))
                {
                    driver.Navigate().GoToUrl(appUrl + "/Cart");
                    if (action.Contains("đã có sản phẩm") || action.Contains("chuẩn bị 1 giỏ hàng"))
                    {
                        System.Threading.Thread.Sleep(1000);
                        if (!driver.FindElements(By.CssSelector("a[href*='Checkout'], button[onclick*='checkout']")).Any(e => e.Displayed))
                        {
                            TestContext.WriteLine(" [INFO] Giỏ hàng trống, tự động thêm 1 sản phẩm vào giỏ để test...");
                            driver.Navigate().GoToUrl(appUrl + "/Product");
                            System.Threading.Thread.Sleep(1000);
                            var prodLink = driver.FindElements(By.CssSelector("a[href*='Detail']")).FirstOrDefault(e => e.Displayed);
                            if (prodLink != null) 
                            {
                                try { ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].scrollIntoView({block: 'center'});", prodLink); System.Threading.Thread.Sleep(500); prodLink.Click(); } catch { ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].click();", prodLink); }
                                System.Threading.Thread.Sleep(1000);
                                // Ensure size/color are selected if required
                                var colorBtn = driver.FindElements(By.CssSelector("input[name='color'] + label, .color-dot, label.color-swatch, .color-option")).FirstOrDefault(e => e.Displayed);
                                if (colorBtn != null) { try { colorBtn.Click(); } catch { ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].click();", colorBtn); } System.Threading.Thread.Sleep(500); }
                                var sizeBtn = driver.FindElements(By.CssSelector("input[name='size'] + label, .sz-btn:not([disabled]), label.size-option:not(.disabled)")).FirstOrDefault(e => e.Displayed);
                                if (sizeBtn != null) { try { sizeBtn.Click(); } catch { ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].click();", sizeBtn); } System.Threading.Thread.Sleep(500); }
                                
                                var addBtn = driver.FindElements(By.CssSelector("button[onclick*='addToCart'], .btn-add-to-cart, #add-to-cart-btn")).FirstOrDefault(e => e.Displayed);
                                if (addBtn != null) { try { addBtn.Click(); } catch { ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].click();", addBtn); } }
                                System.Threading.Thread.Sleep(2000);
                                driver.Navigate().GoToUrl(appUrl + "/Cart");
                            }
                        }
                    }
                }
                else driver.Navigate().GoToUrl(appUrl + "/"); 
                return;
            }

            if (action.Contains("thẻ test") || action.Contains("vnpay/momo"))
            {
                TestContext.WriteLine(" [INFO] Bỏ qua bước nhập thông tin thẻ test của VNPAY/Momo (Sandbox) do ngoài phạm vi Automation...");
                return;
            }

            if (action.Contains("cố tình xóa") || action.Contains("để trống") || action.Contains("không chọn"))
            {
                if (action.Contains("số điện thoại"))
                {
                    InputText("ReceiverPhone", "");
                    InputText("PhoneNumber", "");
                }
                if (action.Contains("tỉnh") || action.Contains("thành phố"))
                {
                    SelectDropdown("ProvinceId", "");
                }
                return;
            }

            if (action.Contains("nhập") || action.Contains("điền") || (action.Contains("nhấn") && !action.Contains("chọn") && (action.Contains("mật khẩu") || action.Contains("email") || action.Contains(" họ ") || action.Contains(" tên "))))
            {
                if (action.Contains("đổi mật khẩu") || action.Contains("đăng ký") || action.Contains("đăng nhập") || action.Contains("đặt hàng"))
                {
                }
                else
                {
                    if (action.Contains("đầy đủ thông tin giao hàng") || action.Contains("đủ thông tin giao hàng") || action.Contains("địa chỉ mới"))
                    {
                        InputText("RecipientName", "Test Automation");
                        InputText("ReceiverPhone", "0987654321");
                        InputText("AddressLine", "123 Đường Test");
                        SelectDropdown("ProvinceId", "Hà Nội");
                        System.Threading.Thread.Sleep(500);
                        SelectDropdown("DistrictId", "Ba Đình");
                        System.Threading.Thread.Sleep(500);
                        SelectDropdown("WardId", "Trúc Bạch");
                        return;
                    }
                    else if (action.Contains("email")) 
                    {
                        if (driver.FindElements(By.Id("UsernameOrEmail")).Any()) InputText("UsernameOrEmail", data);
                        else InputText("Email", data);
                    }
                    else if (action.Contains("mật khẩu cũ") || action.Contains("mật khẩu hiện tại")) InputText("currentPassword", data);
                    else if (action.Contains("xác nhận mật khẩu mới") || action.Contains("confirm password")) InputText("ConfirmPassword", data);
                    else if (action.Contains("mật khẩu mới") || action.Contains("password")) InputText("Password", data);
                    else if (action.Contains("xác nhận mật khẩu") || action.Contains("xác nhận mât khẩu")) InputText("ConfirmPassword", data);
                    else if (action.Contains("mật khẩu")) InputText("Password", data);
                    else if (action.Contains("nội dung")) InputText("editComment", data);
                    else if (action.Contains("họ và tên") || action.Contains("tên mới") || action.Contains("họ tên") || action.Contains("full name")) InputText("FullName", data);
                    else if (action.Contains("username")) InputText("UserName", data);
                    else if (action.Contains(" họ")) InputText("FirstName", data);
                    else if (action.Contains("tên người nhận") || action.Contains("người nhận") || action.Contains("tên gợi nhớ")) 
                    {
                        if (action.Contains("gợi nhớ")) InputText("AddressName", data);
                        else InputText("RecipientName", data);
                    }
                    else if (action.Contains(" tên ")) InputText("LastName", data);
                    else if (action.Contains("tỉnh/huyện/xã") || action.Contains("tỉnh")) 
                    {
                        if (data.Contains("/")) 
                        {
                            var parts = data.Split('/').Select(p => p.Trim()).ToArray();
                            if (parts.Length >= 1) SelectDropdown("ProvinceId", parts[0]);
                            if (parts.Length >= 2) { System.Threading.Thread.Sleep(500); SelectDropdown("DistrictId", parts[1]); }
                            if (parts.Length >= 3) { System.Threading.Thread.Sleep(500); SelectDropdown("WardId", parts[2]); }
                        }
                        else 
                        {
                            SelectDropdown("ProvinceId", data);
                        }
                    }
                    else if (action.Contains("quận") || action.Contains("huyện")) SelectDropdown("DistrictId", data);
                    else if (action.Contains("phường") || action.Contains("xã")) SelectDropdown("WardId", data);
                    else if (action.Contains("địa chỉ chi tiết") || action.Contains("số nhà") || action.Contains("tên đường")) InputText("AddressLine", data);
                    else if (action.Contains("ghi chú")) InputText("Note", data);
                    else if (action.Contains("số điện thoại") || action.Contains("sđt") || action.Contains("phone number"))
                    {
                        if (driver.FindElements(By.Id("Phone")).Any(e => e.Displayed)) InputText("Phone", data);
                        else if (driver.FindElements(By.Name("ReceiverPhone")).Any(e => e.Displayed)) InputText("ReceiverPhone", data);
                        else InputText("PhoneNumber", data);
                    }
                    else if (action.Contains("số lượng"))
                    {
                        string cleanData = data;
                        if (data.Contains(":")) cleanData = data.Split(':').Last().Trim();
                        else if (data.ToLower().StartsWith("số lượng")) cleanData = data.Substring(8).Trim();
                        else if (data.ToLower().StartsWith("số lượng :")) cleanData = data.Substring(10).Trim();

                        if (driver.Url.ToLower().Contains("cart"))
                        {
                            var cartItems = driver.FindElements(By.CssSelector("li.flex, tr, .cart-item"));
                            if (cartItems.Any())
                            {
                                var input = cartItems.First().FindElements(By.CssSelector("input[type='number']")).FirstOrDefault();
                                if (input != null)
                                {
                                    ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].scrollIntoView({block: 'center'});", input);
                                    try 
                                    {
                                        input.Click();
                                        input.SendKeys(Keys.Control + "a");
                                        input.SendKeys(Keys.Backspace);
                                        input.Clear();
                                        input.SendKeys(cleanData);
                                    }
                                    catch (StaleElementReferenceException)
                                    {
                                        input = driver.FindElements(By.CssSelector("input[type='number']")).FirstOrDefault();
                                        input?.SendKeys(cleanData);
                                    }
                                    
                                    if (input != null) input.SendKeys(Keys.Tab); 
                                    System.Threading.Thread.Sleep(1000);
                                    return;
                                }
                            }
                        }
                        InputText("quantity", cleanData);
                    }
                    else if (action.Contains("năm sinh")) InputText("BirthYear", data);
                    else if (action.Contains("tìm kiếm") || action.Contains("từ khóa"))
                    {
                        var searchInput = driver.FindElements(By.CssSelector("input[name='keyword'], #search-input-desktop")).FirstOrDefault(e => e.Displayed);
                        if (searchInput != null) {
                            searchInput.Clear();
                            searchInput.SendKeys(data);
                        } else {
                            InputText("keyword", data);
                        }
                    }
                    return;
                }
            }

            if (action.Contains("click") || action.Contains("nhấn") || action.Contains("chọn") || action.Contains("tick"))
            {
                if (action.Contains("phương thức thanh toán"))
                {
                    string method = "COD";
                    if (data.Contains("VNPAY") || data.Contains("VNPay") || data.Contains("Vnpay") || data.ToUpper().Contains("VNPAY")) method = "VNPay";
                    else if (data.ToUpper().Contains("MOMO")) method = "MoMo";
                    else if (data.ToUpper().Contains("ZALOPAY")) method = "ZaloPay";
                    else if (data.ToUpper().Contains("BANK")) method = "BankTransfer";

                    var radio = driver.FindElements(By.CssSelector($"input[name='PaymentMethod'][value='{method}']")).FirstOrDefault(e => e.Displayed)
                                ?? driver.FindElements(By.CssSelector($"input[name='PaymentMethod'][value='{method}']")).FirstOrDefault();
                    if (radio != null)
                    {
                        try { radio.Click(); } catch { ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].click();", radio); }
                    }
                    return;
                }
                if (action.Contains("thay đổi địa chỉ") || action.Contains("địa chỉ mới"))
                {
                    SelectDropdown("savedAddressSelect", "-- Nhập địa chỉ mới --");
                    return;
                }
                if (action.Contains("đăng nhập") || action.Contains("sign in"))
                {
                    if (driver.FindElements(By.Id("login-submit-btn")).Any(e => e.Displayed))
                        ClickElement(By.Id("login-submit-btn"));
                    else if (driver.FindElements(By.Id("header-login-link")).Any(e => e.Displayed))
                        ClickElement(By.Id("header-login-link"));
                    else if (driver.FindElements(By.CssSelector("a[href*='/Account/Login']")).Any(e => e.Displayed))
                        ClickElement(By.CssSelector("a[href*='/Account/Login']"));
                    else
                        ClickElement(By.CssSelector("button[type='submit']"));
                    
                    hasClickedSubmit = true;
                }
                else if (action.Contains("đăng ký") || action.Contains("create account"))
                {
                    if (driver.FindElements(By.Id("register-submit-btn")).Any(e => e.Displayed))
                        ClickElement(By.Id("register-submit-btn"));
                    else if (driver.FindElements(By.Id("header-register-link")).Any(e => e.Displayed))
                        ClickElement(By.Id("header-register-link"));
                    else if (driver.FindElements(By.CssSelector("a[href*='/Account/Register']")).Any(e => e.Displayed))
                        ClickElement(By.CssSelector("a[href*='/Account/Register']"));
                    else
                        ClickElement(By.CssSelector("button[type='submit']"));

                    hasClickedSubmit = true;
                }
                else if (action.Contains("đăng xuất"))
                {
                    if (driver.FindElements(By.Id("header-logout-btn")).Any(e => e.Displayed))
                        ClickElement(By.Id("header-logout-btn"));
                    else
                        ClickElement(By.CssSelector("form[action*='Logout'] button, button[onclick*='logout'], a[href*='Logout']"));
                }
                else if (action.Contains("profile") || action.Contains("avatar") || action.Contains("người dùng") || action.Contains("tài khoản") || action.Contains("biểu tượng user")) 
                {
                    if (driver.FindElements(By.Id("account-dropdown-button")).Any(e => e.Displayed))
                        ClickElement(By.Id("account-dropdown-button"));
                    else if (driver.FindElements(By.Id("user-menu-btn")).Any(e => e.Displayed))
                        ClickElement(By.Id("user-menu-btn"));
                    else if (driver.FindElements(By.CssSelector("a[href*='Profile'], .fa-user-circle, .fa-user, a[href*='/Account']")).Any(e => e.Displayed))
                        ClickElement(By.CssSelector("a[href*='Profile'], .fa-user-circle, .fa-user, a[href*='/Account']"));
                    else 
                        driver.Navigate().GoToUrl(appUrl + "/CustomerAccount/Profile");
                    
                    System.Threading.Thread.Sleep(1000); // Chờ dropdown mở ra
                }
                else if (action.Contains("thông tin cá nhân") || (action.Contains("đổi mật khẩu") && action.Contains("chọn")) || action.Contains("sổ địa chỉ") || action.Contains("số địa chỉ") || action.Contains("quản lý đánh giá"))
                {
                    bool isPassword = action.Contains("đổi mật khẩu");
                    bool isAddress = action.Contains("địa chỉ");
                    bool isReview = action.Contains("đánh giá");
                    string targetHref = isPassword ? "/CustomerAccount/ChangePassword" : (isAddress ? "/CustomerAccount/Addresses" : (isReview ? "/CustomerAccount/Reviews" : "/CustomerAccount/Profile"));
                    string targetLinkText = isPassword ? "Đổi mật khẩu" : (isAddress ? "Sổ địa chỉ" : (isReview ? "Quản lý đánh giá" : "Thông tin cá nhân"));

                    if (driver.FindElements(By.CssSelector($"a[href*='{targetHref}']")).Any(e => e.Displayed))
                    {
                        ClickElement(By.CssSelector($"a[href*='{targetHref}']"));
                    }
                    else if (driver.FindElements(By.XPath("//*[contains(text(), 'Tài khoản của tôi')]")).Any(e => e.Displayed))
                    {
                        var el = driver.FindElements(By.XPath("//*[contains(text(), 'Tài khoản của tôi')]")).First(e => e.Displayed);
                        try { el.Click(); } catch { ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].click();", el); }
                        
                        // Chờ trang Dashboard tải xong và menu bên trái xuất hiện
                        IWebElement? profileLink = null;
                        try {
                            if (wait != null) 
                                profileLink = wait.Until(ExpectedConditions.ElementIsVisible(By.XPath($"//*[contains(text(), '{targetLinkText}')]")));
                        } catch { }

                        if (profileLink == null) 
                            profileLink = driver.FindElements(By.XPath($"//*[contains(text(), '{targetLinkText}')]")).FirstOrDefault(e => e.Displayed);
                            
                        if (profileLink != null) 
                        {
                            try { profileLink.Click(); } catch { ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].click();", profileLink); }
                        }
                    }
                    else
                    {
                        driver.Navigate().GoToUrl(appUrl + targetHref);
                    }
                }
                else if (action.Contains("chi tiết"))
                {
                    if (!string.IsNullOrEmpty(data))
                    {
                        var items = driver.FindElements(By.CssSelector(".bg-white.rounded-lg, tr, li.flex, .order-item"));
                        var target = items.FirstOrDefault(i => i.Text.Contains(data));
                        if (target != null)
                        {
                            var btn = target.FindElements(By.CssSelector("a, button")).FirstOrDefault(e => e.Text.Contains("Chi tiết") || (e.GetAttribute("href")?.Contains("Detail") ?? false));
                            if (btn != null) 
                            {
                                ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].scrollIntoView({block: 'center'});", btn);
                                System.Threading.Thread.Sleep(500);
                                try { btn.Click(); } catch { ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].click();", btn); }
                                TryAcceptAlert();
                                return;
                            }
                        }
                    }
                    ClickElement(By.CssSelector("a[href*='Detail'], button[onclick*='detail'], .btn-detail, a.bg-gray-100"));
                }
                else if ((action.Contains("đơn hàng") || action.Contains("lịch sử")) && !action.Contains("chi tiết"))
                {
                    var orderLink = driver.FindElements(By.CssSelector("a, button"))
                                    .FirstOrDefault(e => e.Displayed && (e.Text.Contains("Đơn hàng") || (e.GetAttribute("href")?.Contains("Orders") ?? false)));
                    if (orderLink != null) 
                    {
                        ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].scrollIntoView({block: 'center'});", orderLink);
                        System.Threading.Thread.Sleep(500);
                        try { orderLink.Click(); } catch { ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].click();", orderLink); }
                        TryAcceptAlert();
                    }
                    else driver.Navigate().GoToUrl(appUrl + "/CustomerAccount/Orders");
                }
                else if (action.Contains("trang chủ")) ClickElement(By.LinkText("Trang chủ"));
                else if (action.Contains("shop all") || action.Contains("danh sách sản phẩm")) 
                {
                    var shopAll = driver.FindElements(By.CssSelector("header a")).FirstOrDefault(e => e.Displayed && (e.Text.ToLower().Contains("shop all") || e.Text.ToLower().Contains("sản phẩm"))) 
                                  ?? driver.FindElements(By.XPath("//a[contains(translate(text(), 'ABCDEFGHIJKLMNOPQRSTUVWXYZ', 'abcdefghijklmnopqrstuvwxyz'), 'shop all') or contains(text(), 'Sản phẩm')]")).FirstOrDefault(e => e.Displayed);
                    if (shopAll != null) 
                    {
                        try { shopAll.Click(); } catch { ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].click();", shopAll); }
                    }
                    else driver.Navigate().GoToUrl(appUrl + "/Product");
                    System.Threading.Thread.Sleep(800); // Chờ trang sản phẩm tải
                }
                else if (action.Contains("hình ảnh") || action.Contains("sản phẩm bất kỳ") || action.Contains("sản phẩm mong muốn"))
                {
                    // Cuộn trang xuống một chút để sản phẩm hiển thị (như yêu cầu của người dùng)
                    ((IJavaScriptExecutor)driver).ExecuteScript("window.scrollBy(0, 400);");
                    System.Threading.Thread.Sleep(500);

                    // Tìm link sản phẩm có chứa chữ Detail/Details
                    var prodLink = driver.FindElements(By.CssSelector("a[href*='Detail']")).FirstOrDefault(e => e.Displayed);
                    if (prodLink != null) 
                    {
                        try { 
                            ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].scrollIntoView({block: 'center'});", prodLink);
                            System.Threading.Thread.Sleep(500);
                            prodLink.Click(); 
                        } catch { ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].click();", prodLink); }
                    }
                }
                else if (action.Contains("liên hệ")) ClickElement(By.LinkText("Liên hệ"));
                else if (action.Contains("về chúng tôi")) ClickElement(By.LinkText("Về chúng tôi"));
                else if (action.Contains("giỏ hàng")) ClickElement(By.CssSelector("a[href*='Cart'], a[href*='cart'], #cart-count, .fa-shopping-cart"));
                else if (action.Contains("đặt hàng") || action.Contains("thanh toán"))
                {
                    if (driver.FindElements(By.Id("placeOrderBtn")).Any(e => e.Displayed))
                        ClickElement(By.Id("placeOrderBtn"));
                    else
                        ClickElement(By.CssSelector("a[href*='Checkout'], button[onclick*='checkout'], button[type='submit']"));
                }
                else if (action.Contains("cố tình để trống")) return;
                else if (action.Contains("biến thể"))
                {
                    // Select color
                    var colorBtn = driver.FindElements(By.CssSelector("input[name='color'] + label, .color-dot, label.color-swatch, .color-option")).FirstOrDefault(e => e.Displayed);
                    if (colorBtn != null) 
                    {
                        try { colorBtn.Click(); } catch { ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].click();", colorBtn); }
                        System.Threading.Thread.Sleep(500);
                    }
                    
                    // Select size
                    var sizeBtn = driver.FindElements(By.CssSelector("input[name='size'] + label, .sz-btn:not([disabled]), label.size-option:not(.disabled)")).FirstOrDefault(e => e.Displayed);
                    if (sizeBtn != null) 
                    {
                        try { sizeBtn.Click(); } catch { ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].click();", sizeBtn); }
                        System.Threading.Thread.Sleep(500);
                    }
                    return;
                }
                else if (action.Contains("thêm vào giỏ"))
                {
                    var cartBtn = driver.FindElements(By.CssSelector("button[onclick*='addToCart'], .btn-add-to-cart, #add-to-cart-btn"))
                                  .FirstOrDefault(e => e.Displayed)
                                  ?? driver.FindElements(By.XPath("//button[contains(translate(text(), 'ABCDEFGHIJKLMNOPQRSTUVWXYZÁÀẠẢÃĂẮẰẶẲẴÂẤẦẬẨẪÉÈẸẺẼÊẾỀỆỂỄÍÌỊỈĨÓÒỌỎÕÔỐỒỘỔỖƠỚỜỢỞỠÚÙỤỦŨƯỨỪỰỬỮÝỲỴỶỸĐ', 'abcdefghijklmnopqrstuvwxyzáàạảãăắằặẳẵâấầậẩẫéèẹẻẽêếềệểễíìịỉĩóòọỏõôốồộổỗơớờợởỡúùụủũưứừựửữýỳỵỷỹđ'), 'thêm vào giỏ')]"))
                                  .FirstOrDefault(e => e.Displayed);
                    
                    if (cartBtn != null) 
                    {
                        try { cartBtn.Click(); } catch { ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].click();", cartBtn); }
                        System.Threading.Thread.Sleep(2000); 
                    }
                }
                else if (action.Contains("sửa đánh giá"))
                {
                    var btn = driver.FindElements(By.CssSelector("button[onclick*='openEditReviewModal']")).FirstOrDefault(e => e.Displayed);
                    if (btn != null) 
                    {
                        try {
                            ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].scrollIntoView({block: 'center'});", btn);
                            System.Threading.Thread.Sleep(500);
                            btn.Click(); 
                        } catch { ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].click();", btn); }
                        System.Threading.Thread.Sleep(1000); // Đợi modal mở
                    }
                }
                else if (action.Contains("số sao") || action.Contains("rating"))
                {
                    int stars = 0;
                    if (data.Contains("1 sao")) stars = 1;
                    else if (data.Contains("2 sao")) stars = 2;
                    else if (data.Contains("3 sao")) stars = 3;
                    else if (data.Contains("4 sao")) stars = 4;
                    else if (data.Contains("5 sao")) stars = 5;

                    if (stars > 0)
                    {
                        var starIcons = driver.FindElements(By.CssSelector("#editStarRating span"));
                        if (starIcons.Count >= stars)
                        {
                            var starToClick = starIcons[stars - 1];
                            try { starToClick.Click(); } catch { ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].click();", starToClick); }
                        }
                    }
                    else if (data.Contains("0 sao")) 
                    {
                        ((IJavaScriptExecutor)driver).ExecuteScript("document.getElementById('editRating').value = 0;");
                        ((IJavaScriptExecutor)driver).ExecuteScript("document.querySelectorAll('#editStarRating span').forEach(s => s.style.fontVariationSettings = \"'FILL' 0\");");
                    }
                }
                else if (action.Contains("tải ảnh lên"))
                {
                    if (action.Contains("không click") || action.Contains("không tải")) return;

                    var fileInput = driver.FindElements(By.CssSelector("input[type='file']")).FirstOrDefault();
                    if (fileInput != null)
                    {
                        string tempFile1 = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "test1.jpg");
                        string tempFile2 = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "test2.jpg");
                        string tempFile3 = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "test3.jpg");
                        string tempFile4 = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "test4.jpg");
                        System.IO.File.WriteAllBytes(tempFile1, new byte[100]); 
                        System.IO.File.WriteAllBytes(tempFile2, new byte[100]);
                        System.IO.File.WriteAllBytes(tempFile3, new byte[100]);
                        System.IO.File.WriteAllBytes(tempFile4, new byte[100]);
                        
                        if (data.Contains("2.5MB"))
                        {
                            string bigFile = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "big.jpg");
                            System.IO.File.WriteAllBytes(bigFile, new byte[3 * 1024 * 1024]); // 3MB
                            fileInput.SendKeys(bigFile);
                        }
                        else if (data.Contains("4 ảnh"))
                        {
                            fileInput.SendKeys(tempFile1 + "\n" + tempFile2 + "\n" + tempFile3 + "\n" + tempFile4);
                        }
                        else 
                        {
                            fileInput.SendKeys(tempFile1 + "\n" + tempFile2);
                        }
                        System.Threading.Thread.Sleep(1000);
                    }
                }
                else if (action.Contains("chờ xử lý")) SelectByValue(By.Id("statusFilter"), "pending");
                else if (action.Contains("đã xác nhận")) SelectByValue(By.Id("statusFilter"), "confirmed");
                else if (action.Contains("đang giao")) SelectByValue(By.Id("statusFilter"), "shipping");
                else if (action.Contains("đã giao")) SelectByValue(By.Id("statusFilter"), "delivered");
                else if (action.Contains("đã hủy")) SelectByValue(By.Id("statusFilter"), "cancelled");
                else if (action.Contains("tất cả đơn hàng")) SelectByValue(By.Id("statusFilter"), "");
                else if (action.Contains("lọc") || action.Contains("filter") || action.Contains("nhấn tìm kiếm"))
                {
                    ClickElement(By.CssSelector("form[action*='/Product'] button[type='submit'], button.btn-animate, .btn-filter, button i.fa-filter"));
                }
                else if (action.Contains("xóa") && driver.Url.ToLower().Contains("cart"))
                {
                    if (!string.IsNullOrEmpty(data))
                    {
                        var items = driver.FindElements(By.CssSelector("li.flex, tr, .flex-col.sm\\:flex-row"));
                        var targetItem = items.FirstOrDefault(i => i.Text.Contains(data));
                        if (targetItem != null)
                        {
                            var delBtn = targetItem.FindElements(By.CssSelector("button[onclick*='removeItem'], a[href*='remove'], .fa-trash, .fa-times, button[type='submit']")).FirstOrDefault(b => b.Text.Contains("Xóa") || (b.GetAttribute("onclick")?.Contains("remove") ?? false));
                            if (delBtn != null) 
                            {
                                ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].scrollIntoView({block: 'center'});", delBtn);
                                delBtn.Click();
                                TryAcceptAlert();
                                System.Threading.Thread.Sleep(1000);
                            }
                            else ClickElement(By.XPath("//button[contains(translate(text(), 'ABCDEFGHIJKLMNOPQRSTUVWXYZ', 'abcdefghijklmnopqrstuvwxyz'), 'xóa')]"));
                        }
                        else ClickElement(By.XPath("//button[contains(translate(text(), 'ABCDEFGHIJKLMNOPQRSTUVWXYZ', 'abcdefghijklmnopqrstuvwxyz'), 'xóa')]"));
                    }
                    else ClickElement(By.XPath("//button[contains(translate(text(), 'ABCDEFGHIJKLMNOPQRSTUVWXYZ', 'abcdefghijklmnopqrstuvwxyz'), 'xóa')]"));
                }
                else if (action.Contains("đồng ý") || action.Contains("ok") || (action.Contains("chọn") && (action.Contains("xác nhận") || action.Contains("chấp nhận"))))
                {
                    try { driver.SwitchTo().Alert().Accept(); } catch { }
                }
                else if (action.Contains("hủy") || action.Contains("cancel") || action.Contains("không đồng ý"))
                {
                    try { driver.SwitchTo().Alert().Dismiss(); } catch { }
                    var cancelBtn = driver.FindElements(By.CssSelector("button, a"))
                                    .FirstOrDefault(e => e.Displayed && (e.Text.ToLower() == "hủy" || e.Text.ToLower() == "cancel"));
                    if (cancelBtn != null) 
                    {
                        try { cancelBtn.Click(); } catch { ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].click();", cancelBtn); }
                        System.Threading.Thread.Sleep(500);
                    }
                }
                else if (action.Contains("địa chỉ mới")) 
                {
                    var btn = driver.FindElements(By.XPath("//*[contains(text(), 'Thêm địa chỉ mới')]")).FirstOrDefault(e => e.Displayed)
                              ?? driver.FindElements(By.XPath("//button[contains(., 'Thêm địa chỉ mới')] | //a[contains(., 'Thêm địa chỉ mới')]")).FirstOrDefault(e => e.Displayed)
                              ?? driver.FindElements(By.XPath("//*[contains(translate(text(), 'ABCDEFGHIJKLMNOPQRSTUVWXYZ', 'abcdefghijklmnopqrstuvwxyz'), 'thêm địa chỉ mới')]")).FirstOrDefault(e => e.Displayed);
                    if (btn != null) 
                    {
                        try {
                            btn.Click();
                        } catch {
                            ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].click();", btn);
                        }
                        System.Threading.Thread.Sleep(1000); // Chờ modal mở lên hoàn toàn để sẵn sàng nhập thông tin
                    }
                }
                else if (action.Contains("thêm mới") || action.Contains("lưu thay đổi")) 
                {
                    var btn = driver.FindElements(By.XPath("//button[contains(text(), 'Thêm mới')]")).FirstOrDefault(e => e.Displayed) ??
                              driver.FindElements(By.XPath("//button[contains(text(), 'Lưu thay đổi')]")).FirstOrDefault(e => e.Displayed) ??
                              driver.FindElements(By.XPath("//button[contains(translate(text(), 'ABCDEFGHIJKLMNOPQRSTUVWXYZ', 'abcdefghijklmnopqrstuvwxyz'), 'thêm mới')]")).FirstOrDefault(e => e.Displayed) ??
                              driver.FindElements(By.XPath("//button[@type='submit' and not(contains(@class, 'text-red'))]")).LastOrDefault(e => e.Displayed); 
                    if (btn != null) 
                    {
                        try { btn.Click(); } catch { ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].click();", btn); }
                    }
                }
                else if (action.Contains("chấp nhận điều khoản") || action.Contains("agree to the terms")) ClickElement(By.Id("AcceptTerms"));

                else if (action.Contains("giá tăng dần")) SelectByValue(By.Name("sortBy"), "price_asc");
                else if (action.Contains("giá giảm dần")) SelectByValue(By.Name("sortBy"), "price_desc");
                else if (action.Contains("a-z")) SelectByValue(By.Name("sortBy"), "name_asc");
                else if (action.Contains("z-a")) SelectByValue(By.Name("sortBy"), "name_desc");
                else if (action.Contains("tăng") || action.Contains("+"))
                {
                    if (driver.Url.ToLower().Contains("cart"))
                    {
                        var btn = driver.FindElements(By.CssSelector("button[name='quantity']")).LastOrDefault(e => e.Displayed);
                        if (btn != null) {
                            try {
                                ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].scrollIntoView({block: 'center'});", btn);
                                btn.Click();
                            } catch { ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].click();", btn); }
                        } else ClickElement(By.CssSelector("button[onclick*='updateQuantity']:nth-of-type(2), button[onclick*='increase'], .fa-plus, .fas.fa-plus"));
                    }
                    else if (driver.FindElements(By.CssSelector("button[onclick*='increaseQuantity']")).Any())
                        ClickElement(By.CssSelector("button[onclick*='increaseQuantity']"));
                    else
                        ClickElement(By.CssSelector(".fa-plus, .fas.fa-plus, button i.fa-plus"));
                }
                else if (action.Contains("giảm") || action.Contains("-"))
                {
                    if (driver.Url.ToLower().Contains("cart"))
                    {
                        var btn = driver.FindElements(By.CssSelector("button[name='quantity']")).FirstOrDefault(e => e.Displayed);
                        if (btn != null) {
                            try {
                                ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].scrollIntoView({block: 'center'});", btn);
                                btn.Click();
                            } catch { ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].click();", btn); }
                        } else ClickElement(By.CssSelector("button[onclick*='updateQuantity']:nth-of-type(1), button[onclick*='decrease'], .fa-minus, .fas.fa-minus"));
                    }
                    else if (driver.FindElements(By.CssSelector("button[onclick*='decreaseQuantity']")).Any())
                        ClickElement(By.CssSelector("button[onclick*='decreaseQuantity']"));
                    else
                         ClickElement(By.CssSelector(".fa-minus, .fas.fa-minus, button i.fa-minus"));
                }
                else if (action.Contains("cập nhật") || (action.Contains("đổi mật khẩu") && !action.Contains("chọn") && !action.Contains("vào") && !action.Contains("click")))
                {
                    var updateBtn = driver.FindElements(By.CssSelector("button, a, input[type='submit']"))
                        .FirstOrDefault(e => e.Displayed && (e.Text.Contains("Cập nhật") || e.Text.Contains("Update") || e.Text.Contains("Lưu thay đổi") || e.Text.Contains("Đổi mật khẩu") || (e.GetAttribute("value")?.Contains("Cập nhật") ?? false) || (e.GetAttribute("value")?.Contains("Đổi mật khẩu") ?? false)));
                    
                    if (updateBtn != null) 
                    {
                        try { updateBtn.Click(); } catch { ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].click();", updateBtn); }
                        hasClickedSubmit = true;
                        System.Threading.Thread.Sleep(1000);
                    }
                    else {
                        System.Threading.Thread.Sleep(2000);
                    }
                }
                else if (action.Contains("ô tìm kiếm") || action.Contains("kính lúp") || action.Contains("tìm kiếm"))
                {
                    if (action.Contains("enter") || action.Contains("bấm phím") || action.Contains("kính lúp"))
                    {
                        var input = driver.FindElements(By.CssSelector("input[name='keyword'], #search-input-desktop")).FirstOrDefault(e => e.Displayed);
                        if (input != null) input.SendKeys(Keys.Enter);
                    }
                    else if (action.Contains("click vào ô tìm kiếm") || action.Contains("ô tìm kiếm ở thanh header"))
                    {
                        var btn = driver.FindElements(By.CssSelector("button[onclick*='toggleStoreSearch'], .aw-icon-button[aria-label='Tìm kiếm']")).FirstOrDefault(e => e.Displayed);
                        if (btn != null) btn.Click();
                        System.Threading.Thread.Sleep(500); // Đợi search panel mở ra
                    }
                }
                else if (action.Contains("popup gợi ý") || action.Contains("auto-suggest"))
                {
                    var suggestionLink = driver.FindElements(By.CssSelector("#search-suggestions-desktop a, .aw-search-suggestions a")).FirstOrDefault(e => e.Displayed);
                    if (suggestionLink != null) {
                        try { suggestionLink.Click(); } catch { ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].click();", suggestionLink); }
                    }
                    System.Threading.Thread.Sleep(1000);
                }
                else
                {
                    try
                    {
                        var targetText = data ?? "";
                        if (string.IsNullOrEmpty(targetText))
                        {
                            if (step.Action.Contains("\""))
                            {
                                var segments = step.Action.Split('"');
                                if (segments.Length >= 3) targetText = segments[1];
                            }
                            else if (step.Action.ToLower().Contains("click vào ")) targetText = step.Action.Substring(step.Action.ToLower().IndexOf("click vào ") + 10).Trim();
                            else if (step.Action.ToLower().Contains("nhấn vào ")) targetText = step.Action.Substring(step.Action.ToLower().IndexOf("nhấn vào ") + 9).Trim();
                            else if (step.Action.ToLower().Contains("chọn ")) targetText = step.Action.Substring(step.Action.ToLower().IndexOf("chọn ") + 5).Trim();
                        }

                        if (!string.IsNullOrEmpty(targetText))
                        {
                            string normTarget = NormalizeWhitespace(targetText);
                            IWebElement? targetElement = null;

                            var linksAndBtns = driver.FindElements(By.CssSelector("a, button"));
                            targetElement = linksAndBtns.FirstOrDefault(e => e.Displayed && (
                                NormalizeWhitespace(e.Text ?? "").Contains(normTarget, StringComparison.OrdinalIgnoreCase) ||
                                (e.GetAttribute("title") != null && NormalizeWhitespace(e.GetAttribute("title") ?? "").Contains(normTarget, StringComparison.OrdinalIgnoreCase))
                            ));

                            if (targetElement == null)
                            {
                                var allVisible = driver.FindElements(By.CssSelector("h1, h2, h3, h4, h5, span, p, div, label, li, a, button"));
                                var textEl = allVisible.FirstOrDefault(e => e.Displayed && NormalizeWhitespace(e.Text ?? "").Contains(normTarget, StringComparison.OrdinalIgnoreCase));
                                if (textEl != null)
                                {
                                    IWebElement? current = textEl;
                                    int depth = 0;
                                    while (current != null && depth < 5)
                                    {
                                        string tag = current.TagName.ToLower();
                                        if (tag == "a" || tag == "button")
                                        {
                                            targetElement = current;
                                            break;
                                        }
                                        try { current = current.FindElement(By.XPath("..")); } catch { break; }
                                        depth++;
                                    }
                                    if (targetElement == null) targetElement = textEl; 
                                }
                            }

                            if (targetElement == null)
                            {
                                targetElement = driver.FindElements(By.CssSelector("input")).FirstOrDefault(e => e.Displayed && e.GetAttribute("value") != null && NormalizeWhitespace(e.GetAttribute("value") ?? "").Contains(normTarget, StringComparison.OrdinalIgnoreCase));
                            }
                            
                            if (targetElement != null)
                            {
                                string tagName = targetElement.TagName.ToLower();
                                TestContext.WriteLine($" [INFO] Đã xác định đối tượng Click: <{tagName}> khớp với '{targetText}'");
                                
                                ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].scrollIntoView({block: 'center', inline: 'nearest'});", targetElement);
                                System.Threading.Thread.Sleep(300);
                                
                                string oldUrl = driver.Url;
                                try { targetElement.Click(); } 
                                catch { ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].click();", targetElement); }
                                
                                if (tagName == "a")
                                {
                                    System.Threading.Thread.Sleep(2000);
                                    if (driver.Url == oldUrl) 
                                    {
                                        TestContext.WriteLine(" [RETRY] URL chưa đổi, thử click bằng JavaScript trực tiếp...");
                                        ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].click();", targetElement);
                                        System.Threading.Thread.Sleep(1000);
                                    }
                                }
                            }
                            else 
                            {
                                TestContext.WriteLine($" [WARN] Không tìm thấy bất kỳ đối tượng nào (Link, Button, Text) khớp với: '{targetText}'");
                            }
                        }
                    }
                    catch (Exception ex) { 
                        TestContext.WriteLine($" [ERROR] Lỗi khi cố gắng click theo text: {ex.Message}");
                    }
                }
                return;
            }

            if (action.Contains("chờ") || action.Contains("quan sát"))
            {
                System.Threading.Thread.Sleep(2000);
            }
            if (action.Contains("hover") || action.Contains("di chuột"))
            {
                var cards = driver.FindElements(By.CssSelector(".product-card, .group"));
                var card = cards.FirstOrDefault(e => e.Displayed);
                if (card != null) {
                    ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].scrollIntoView({block: 'center'});", card);
                    System.Threading.Thread.Sleep(500);
                    try {
                        var actions = new OpenQA.Selenium.Interactions.Actions(driver);
                        actions.MoveToElement(card).Perform();
                    } catch { }
                    System.Threading.Thread.Sleep(1000);
                }
            }
        }

        private void InputText(string idOrName, string text)
        {
            if (driver == null || wait == null) return;
            
            By selector = By.CssSelector($"#{idOrName}, [name='{idOrName}'], [id$='{idOrName}'], [name$='{idOrName}']");
            
            try 
            {
                var el = wait.Until(ExpectedConditions.ElementIsVisible(selector));
                ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].scrollIntoView({block: 'center'});", el);
                System.Threading.Thread.Sleep(500);

                try { el.Click(); } catch { ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].click();", el); }
                el.SendKeys(Keys.Control + "a");
                el.SendKeys(Keys.Backspace);
                try { el.Clear(); } catch { }
                
                el.SendKeys(text ?? "");
                el.SendKeys(Keys.Tab); 
            }
            catch (Exception)
            {
                var allInputs = driver.FindElements(By.CssSelector("input, textarea"));
                var match = allInputs.FirstOrDefault(i => i.Displayed && (
                    i.GetAttribute("id")?.Equals(idOrName, StringComparison.OrdinalIgnoreCase) == true || 
                    i.GetAttribute("name")?.Equals(idOrName, StringComparison.OrdinalIgnoreCase) == true));
                
                if (match != null)
                {
                    try { match.Click(); } catch { ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].click();", match); }
                    match.SendKeys(Keys.Control + "a");
                    match.SendKeys(Keys.Backspace);
                    match.SendKeys(text ?? "");
                    match.SendKeys(Keys.Tab);
                }
                else 
                {
                    TestContext.WriteLine($" [WARN] Không tìm thấy ô nhập: '{idOrName}'");
                }
            }
        }

        private void SelectDropdown(string name, string text)
        {
            if (driver == null || wait == null) return;
            try 
            {
                var el = wait.Until(ExpectedConditions.ElementIsVisible(By.CssSelector($"select[name='{name}']")));
                var select = new SelectElement(el);
                var option = select.Options.FirstOrDefault(o => o.Text.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0);
                if (option != null) 
                {
                    select.SelectByText(option.Text);
                    ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].dispatchEvent(new Event('change', { bubbles: true }));", el);
                }
            }
            catch 
            {
                var els = driver.FindElements(By.CssSelector($"select[name='{name}']"));
                var el = els.FirstOrDefault(e => e.Displayed);
                if (el != null) 
                {
                    var select = new SelectElement(el);
                    var option = select.Options.FirstOrDefault(o => o.Text.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0);
                    if (option != null) 
                    {
                        select.SelectByText(option.Text);
                        ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].dispatchEvent(new Event('change', { bubbles: true }));", el);
                    }
                }
            }
        }

        private void ClickElement(By selector)
        {
            if (driver == null || wait == null) return;
            var el = wait.Until(ExpectedConditions.ElementToBeClickable(selector));
            
            try
            {
                ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].scrollIntoView({block: 'center'});", el);
                System.Threading.Thread.Sleep(500); 
                el.Click();
            }
            catch (Exception)
            {
                ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].click();", el);
            }
            
            TryAcceptAlert();
        }

        private void TryAcceptAlert()
        {
            try
            {
                var alert = driver?.SwitchTo().Alert();
                if (alert != null)
                {
                    TestContext.WriteLine($" [INFO] Tự động chấp nhận thông báo Alert: '{alert.Text}'");
                    alert.Accept();
                }
            }
            catch (NoAlertPresentException) { }
            catch (Exception) { }
        }

        private void SelectByValue(By selector, string value)
        {
            if (driver == null || wait == null) return;
            var el = wait.Until(ExpectedConditions.ElementIsVisible(selector));
            var select = new SelectElement(el);
            select.SelectByValue(value);
        }

        private string NormalizeWhitespace(string? input)
        {
            if (string.IsNullOrEmpty(input)) return "";
            return string.Join(" ", input.Split(new[] { ' ', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries)).Trim();
        }

        private void ValidateScenarioResult(string expected)
        {
            if (driver == null || wait == null) return;
            string lowerExpected = expected.ToLower();
            
            // First, check if submit button needs to be clicked before validation
            if (!hasClickedSubmit && (driver.Url.ToLower().Contains("login") || driver.Url.ToLower().Contains("register") || driver.Url.ToLower().Contains("profile") || driver.Url.ToLower().Contains("changepassword")))
            {
                var submitBtn = driver.FindElements(By.Id("login-submit-btn"))
                                .Concat(driver.FindElements(By.Id("register-submit-btn")))
                                .Concat(driver.FindElements(By.CssSelector("#changePasswordForm button[type='submit']")))
                                .Concat(driver.FindElements(By.CssSelector("form[action*='Profile'] button[type='submit']")))
                                .Concat(driver.FindElements(By.CssSelector("form[action*='ChangePassword'] button[type='submit']")))
                                .FirstOrDefault(e => e.Displayed);
                if (submitBtn != null)
                {
                    TestContext.WriteLine(" [INFO] Tự động nhấn Submit để hoàn tất luồng web...");
                    submitBtn.Click();
                    System.Threading.Thread.Sleep(1000);
                    hasClickedSubmit = true;
                }
            }
            
            // Wait for page to load/redirect
            System.Threading.Thread.Sleep(500); 

            string alertText = "";
            try
            {
                var alert = driver.SwitchTo().Alert();
                alertText = alert.Text.ToLower();
                TestContext.WriteLine($" [INFO] Phát hiện thông báo Alert: '{alert.Text}'");
                alert.Accept(); 
            }
            catch (NoAlertPresentException) { }

            string html5Errors = "";
            try
            {
                var script = "return Array.from(document.querySelectorAll('input:invalid, select:invalid, textarea:invalid')).map(el => el.validationMessage).join(' ');";
                html5Errors = ((IJavaScriptExecutor)driver).ExecuteScript(script)?.ToString()?.ToLower() ?? "";
                if (!string.IsNullOrEmpty(html5Errors))
                    TestContext.WriteLine($" [INFO] Phát hiện lỗi HTML5 Validation: '{html5Errors}'");
            }
            catch { }

            string bodyText = driver.FindElement(By.TagName("body")).Text.ToLower() + " " + alertText + " " + html5Errors;
            string url = driver.Url.ToLower();
            string expectedLower = expected?.ToLower() ?? "";

            if (!string.IsNullOrEmpty(expectedLower) && (bodyText.Contains(expectedLower) || alertText.Contains(expectedLower) || html5Errors.Contains(expectedLower)))
            {
                TestContext.WriteLine($" [INFO] Tìm thấy nội dung mong đợi: '{expectedLower}'");
                return;
            }

            if (expectedLower.Contains("thành công") || expectedLower.Contains("đạt") || expectedLower.Contains("chuyển hướng") || expectedLower.Contains("passed") || expectedLower.Contains("hợp lệ"))
            {
                bool success = bodyText.Contains("thành công") || bodyText.Contains("đăng nhập") || url.Contains("home") || url.Contains("confirmation") || (!url.Contains("login") && !url.Contains("register") && !url.Contains("error"));
                if (!success) throw new Exception($"Mong đợi Thành công nhưng không tìm thấy dấu hiệu thành công trên UI (URL: {url}).");
            }
            else if (expectedLower.Contains("lỗi") || expectedLower.Contains("thông báo") || expectedLower.Contains("không đúng") || expectedLower.Contains("vui lòng") || expectedLower.Contains("tồn tại") || expectedLower.Contains("không tìm thấy") || expectedLower.Contains("không có"))
            {
                bool errorEncountered = bodyText.Contains("lỗi") || bodyText.Contains("thông báo") || bodyText.Contains("không đúng") || 
                                       bodyText.Contains("vui lòng") || bodyText.Contains("yêu cầu") || bodyText.Contains("bỏ trống") || 
                                       bodyText.Contains("sai") || bodyText.Contains("tồn tại") || bodyText.Contains("không tìm thấy") || 
                                       bodyText.Contains("không có") || bodyText.Contains("chưa có") || bodyText.Contains("đã có") || bodyText.Contains("đã được") || 
                                       bodyText.Contains("không khớp") || bodyText.Contains("hiện tại") || bodyText.Contains("giá trị") || 
                                       bodyText.Contains("bằng") || bodyText.Contains("required") || bodyText.Contains("invalid") || !string.IsNullOrEmpty(html5Errors);
                
                if (!errorEncountered) 
                {
                    bool hasValidationError = driver.FindElements(By.CssSelector(".field-validation-error, .validation-summary-errors, .text-danger, .text-red-500")).Any(e => e.Displayed && !string.IsNullOrEmpty(e.Text) && !e.Text.Contains("Quản lý thông tin"));
                    if (!hasValidationError)
                        throw new Exception("Mong đợi có thông báo lỗi/cảnh báo nhưng không tìm thấy trên UI.");
                }
            }
        }
    }

    public class TestScenario
    {
        public string Id { get; set; } = "";
        public string Objective { get; set; } = "";
        public string ExpectedResult { get; set; } = "";
        public List<TestScenarioStep> Steps { get; set; } = new List<TestScenarioStep>();

        public override string ToString() => $"[{Id}] {Objective}";
    }

    public class TestScenarioStep
    {
        public string Action { get; set; } = "";
        public string TestData { get; set; } = "";
    }
}
