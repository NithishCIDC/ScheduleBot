using Microsoft.Playwright;

class Program
{
    static async Task Main()
    {
        try
        {
            Console.WriteLine("🚀 Starting EazeWork login bot...");

            // Read secrets
            var corpUrl = Environment.GetEnvironmentVariable("CORP_URL");
            var username = Environment.GetEnvironmentVariable("LOGIN_USER");
            var password = Environment.GetEnvironmentVariable("LOGIN_PASS");

            // Validate secrets
            if (string.IsNullOrEmpty(corpUrl) || string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                Console.WriteLine("❌ Missing required environment variables!");
                Environment.Exit(1);
            }

            Console.WriteLine($"📍 Corp URL: {corpUrl}");
            Console.WriteLine($"👤 Username: {username?.Substring(0, Math.Min(3, username.Length))}***");

            using var playwright = await Playwright.CreateAsync();
            Console.WriteLine("✅ Playwright initialized");

            await using var browser = await playwright.Chromium.LaunchAsync(new()
            {
                Headless = true
            });
            Console.WriteLine("✅ Browser launched");

            var context = await browser.NewContextAsync();
            var page = await context.NewPageAsync();

            // Navigate to login page
            Console.WriteLine("🌐 Navigating to login page...");
            await page.GotoAsync("https://www.eazework.com/Login/",
                new() { WaitUntil = WaitUntilState.NetworkIdle });
            Console.WriteLine("✅ Login page loaded");

            // Fill login form
            Console.WriteLine("📝 Filling login form...");
            await page.FillAsync("#txtCorpURL", corpUrl);
            await page.FillAsync("#txtLogin", username);
            await page.FillAsync("#Password", password);
            Console.WriteLine("✅ Form filled");

            // Take screenshot before login
            await page.ScreenshotAsync(new()
            {
                Path = "before-login.png",
                FullPage = true
            });
            Console.WriteLine("📸 Screenshot taken: before-login.png");

            // Click Login
            Console.WriteLine("🔐 Submitting login...");
            await page.ClickAsync("#btnLogin");

            // Wait for navigation / dashboard
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

            // Add small delay to ensure page is fully loaded
            await Task.Delay(2000);

            // Check if login was successful
            var currentUrl = page.Url;
            Console.WriteLine($"📍 Current URL: {currentUrl}");

            // Optional: Check for error messages
            var errorElement = await page.QuerySelectorAsync(".error-message, .alert-danger, #lblErrorMsg");
            if (errorElement != null)
            {
                var errorText = await errorElement.InnerTextAsync();
                Console.WriteLine($"⚠️ Possible error: {errorText}");
            }

            // Take screenshot after login
            await page.ScreenshotAsync(new()
            {
                Path = "after-login.png",
                FullPage = true
            });
            Console.WriteLine("📸 Screenshot taken: after-login.png");

            // Check if we're still on login page (login failed)
            if (currentUrl.Contains("/Login/", StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine("⚠️ Warning: Still on login page. Login may have failed.");
            }
            else
            {
                Console.WriteLine("✅ Login submitted successfully!");
                Console.WriteLine($"✅ Redirected to: {currentUrl}");
            }

            Console.WriteLine($"⏰ Completed at: {DateTime.Now:yyyy-MM-dd HH:mm:ss} UTC");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Error occurred: {ex.Message}");
            Console.WriteLine($"Stack trace: {ex.StackTrace}");
            Environment.Exit(1);
        }
    }
}