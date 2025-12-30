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

            // Click the Login button
            Console.WriteLine("🔐 Clicking login button...");
            await page.ClickAsync("#btnLogin");

            // Wait for response
            await Task.Delay(3000);

            // Check if Force Login button appeared (becomes visible when already logged in elsewhere)
            var forceLoginButton = await page.QuerySelectorAsync("#btnForceLogin");

            if (forceLoginButton != null)
            {
                // Check if it's visible (not display:none)
                var isVisible = await forceLoginButton.IsVisibleAsync();

                if (isVisible)
                {
                    Console.WriteLine("⚠️ Already logged in elsewhere - Force Login required");

                    // Take screenshot showing the force login prompt
                    await page.ScreenshotAsync(new()
                    {
                        Path = "force-login-required.png",
                        FullPage = true
                    });
                    Console.WriteLine("📸 Screenshot taken: force-login-required.png");

                    // Click Force Login to proceed
                    Console.WriteLine("🔓 Clicking Force Login button...");
                    await page.ClickAsync("#btnForceLogin");

                    // Wait for force login to complete
                    await Task.Delay(3000);
                    await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
                    Console.WriteLine("✅ Force Login clicked successfully");
                }
            }
            else
            {
                Console.WriteLine("✅ No force login needed - proceeding normally");
                await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
            }

            // Get final URL
            var currentUrl = page.Url;
            Console.WriteLine($"📍 Current URL: {currentUrl}");

            // Take screenshot after login
            await page.ScreenshotAsync(new()
            {
                Path = "after-login.png",
                FullPage = true
            });
            Console.WriteLine("📸 Screenshot taken: after-login.png");

            // Verify we're not still on login page
            if (currentUrl.Contains("/Login/", StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine("❌ Login failed: Still on login page");

                // Check for error messages
                var errorElements = await page.QuerySelectorAllAsync(".error-message, .alert-danger, .bg-danger");
                foreach (var errorElement in errorElements)
                {
                    var isVisible = await errorElement.IsVisibleAsync();
                    if (isVisible)
                    {
                        var errorText = await errorElement.InnerTextAsync();
                        Console.WriteLine($"⚠️ Error: {errorText.Trim()}");
                    }
                }

                Environment.Exit(1);
            }
            else
            {
                Console.WriteLine("✅ Login successful!");
                Console.WriteLine($"✅ Dashboard URL: {currentUrl}");
            }

            // Wait a bit for the page to fully load
            await Task.Delay(2000);

            // Check if "Record In-Time" button is visible
            var recordInButton = await page.QuerySelectorAsync("#btnMarkIn");

            if (recordInButton != null)
            {
                var isRecordInVisible = await recordInButton.IsVisibleAsync();

                if (isRecordInVisible)
                {
                    Console.WriteLine("🕐 'Record In-Time' button found and visible");

                    // Take screenshot before clicking
                    await page.ScreenshotAsync(new()
                    {
                        Path = "before-record-in.png",
                        FullPage = true
                    });
                    Console.WriteLine("📸 Screenshot taken: before-record-in.png");

                    // Click the Record In-Time button
                    await recordInButton.ClickAsync();
                    Console.WriteLine("✅ Clicked 'Record In-Time' button");

                    // Wait for the action to complete
                    await Task.Delay(2000);
                    await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

                    // Take screenshot after clicking
                    await page.ScreenshotAsync(new()
                    {
                        Path = "after-record-in.png",
                        FullPage = true
                    });
                    Console.WriteLine("📸 Screenshot taken: after-record-in.png");
                }
                else
                {
                    Console.WriteLine("ℹ️ 'Record In-Time' button exists but is not visible (already marked in or not needed)");
                }
            }
            else
            {
                Console.WriteLine("ℹ️ 'Record In-Time' button not found on page (may have already marked in-time)");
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