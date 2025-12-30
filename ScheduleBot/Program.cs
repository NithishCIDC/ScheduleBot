using Microsoft.Playwright;
using System.Globalization;

class Program
{
    static async Task Main()
    {
        try
        {
            Console.WriteLine("🚀 Starting EazeWork login bot... (Version 2.2 - Holiday Check)");
            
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
            Console.WriteLine("⏳ Waiting for server response (4 seconds)...");
            await Task.Delay(4000);
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

            // Check current URL
            var currentUrl = page.Url;
            Console.WriteLine($"📍 Current URL after login click: {currentUrl}");

            // Take screenshot after first login attempt
            await page.ScreenshotAsync(new()
            {
                Path = "after-first-login-click.png",
                FullPage = true
            });
            Console.WriteLine("📸 Screenshot taken: after-first-login-click.png");

            // Check if still on login page
            if (currentUrl.Contains("/Login/", StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine("⚠️ Still on login page - checking for Force Login requirement...");
                
                // Look for ANY visible button with "Force Login" text
                var forceLoginButtons = await page.QuerySelectorAllAsync("input[type='submit'][value='Force Login'], button:has-text('Force Login')");
                
                Console.WriteLine($"🔍 Found {forceLoginButtons.Count} buttons with 'Force Login' text");
                
                IElementHandle? visibleForceButton = null;
                
                foreach (var button in forceLoginButtons)
                {
                    var isVisible = await button.IsVisibleAsync();
                    var buttonId = await button.GetAttributeAsync("id");
                    Console.WriteLine($"🔍 Button #{buttonId} - Visible: {isVisible}");
                    
                    if (isVisible)
                    {
                        visibleForceButton = button;
                        break;
                    }
                }
                
                if (visibleForceButton != null)
                {
                    Console.WriteLine("✅ Found visible Force Login button - proceeding to click");
                    
                    // Take screenshot before force login
                    await page.ScreenshotAsync(new()
                    {
                        Path = "before-force-login.png",
                        FullPage = true
                    });
                    Console.WriteLine("📸 Screenshot taken: before-force-login.png");
                    
                    // Click the visible Force Login button
                    Console.WriteLine("🔓 Clicking Force Login button...");
                    await visibleForceButton.ClickAsync();
                    
                    // Wait for force login to complete
                    Console.WriteLine("⏳ Waiting for force login to complete (4 seconds)...");
                    await Task.Delay(4000);
                    await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
                    
                    Console.WriteLine("✅ Force Login clicked");
                    
                    // Update current URL
                    currentUrl = page.Url;
                    Console.WriteLine($"📍 Current URL after force login: {currentUrl}");
                }
                else
                {
                    Console.WriteLine("❌ No visible Force Login button found");
                    
                    // Check for error messages on the page
                    var errorElements = await page.QuerySelectorAllAsync(".error-message, .alert-danger, .bg-danger, .text-danger");
                    var errorMessages = new List<string>();
                    
                    foreach (var errorElement in errorElements)
                    {
                        var isErrorVisible = await errorElement.IsVisibleAsync();
                        if (isErrorVisible)
                        {
                            var errorText = await errorElement.InnerTextAsync();
                            errorMessages.Add(errorText.Trim());
                            Console.WriteLine($"⚠️ Found error: {errorText.Trim()}");
                        }
                    }
                    
                    if (errorMessages.Any())
                    {
                        throw new Exception($"Login failed with errors: {string.Join(", ", errorMessages)}");
                    }
                    else
                    {
                        throw new Exception("Login failed: Still on login page with no visible Force Login button");
                    }
                }
            }
            else
            {
                Console.WriteLine("✅ Successfully navigated away from login page");
            }

            // Take final screenshot after login
            await page.ScreenshotAsync(new()
            {
                Path = "after-login.png",
                FullPage = true
            });
            Console.WriteLine("📸 Screenshot taken: after-login.png");

            // Final verification
            currentUrl = page.Url;
            if (currentUrl.Contains("/Login/", StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine("❌ Login failed: Still on login page after all attempts");
                Environment.Exit(1);
            }

            Console.WriteLine("✅ Login successful!");
            Console.WriteLine($"✅ Dashboard URL: {currentUrl}");

            // Wait for page to fully load
            await Task.Delay(2000);

            // Check for company holiday before recording in-time
            Console.WriteLine("🗓️ Checking for company holidays...");
            bool isHoliday = await CheckIfTodayIsHoliday(page);

            if (isHoliday)
            {
                Console.WriteLine("🎉 Today is a company holiday - skipping 'Record In-Time'");
                Console.WriteLine($"⏰ Completed at: {DateTime.Now:yyyy-MM-dd HH:mm:ss} UTC");
                return; // Exit successfully without recording in-time
            }

            // Check if "Record In-Time" button is visible
            Console.WriteLine("🔍 Checking for 'Record In-Time' button...");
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
            
            // Exit with error code
            Environment.Exit(1);
        }
    }

    static async Task<bool> CheckIfTodayIsHoliday(IPage page)
    {
        try
        {
            // Get today's date in IST
            var istTimeZone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Kolkata");
            var todayIST = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, istTimeZone);
            var todayDateString = todayIST.ToString("dd/MM/yyyy");
            
            Console.WriteLine($"📅 Today's date (IST): {todayDateString}");

            // Look for the holiday table
            var holidayTable = await page.QuerySelectorAsync("table.table-striped tbody");
            
            if (holidayTable == null)
            {
                Console.WriteLine("⚠️ Holiday table not found on page");
                return false;
            }

            // Get the first row (active holiday)
            var firstRow = await holidayTable.QuerySelectorAsync("tr.DataRow[data-active='active']");
            
            if (firstRow == null)
            {
                Console.WriteLine("ℹ️ No active holiday row found");
                return false;
            }

            // Get the date cell (second td)
            var dateCells = await firstRow.QuerySelectorAllAsync("td");
            
            if (dateCells.Count < 2)
            {
                Console.WriteLine("⚠️ Holiday row doesn't have enough columns");
                return false;
            }

            var dateCell = dateCells[1];
            var holidayDateText = await dateCell.InnerTextAsync();
            holidayDateText = holidayDateText.Trim();
            
            Console.WriteLine($"📅 Active holiday date: {holidayDateText}");

            // Get holiday name from first cell
            var holidayNameCell = dateCells[0];
            var holidayName = await holidayNameCell.InnerTextAsync();
            holidayName = holidayName.Trim();

            if (holidayDateText == todayDateString)
            {
                Console.WriteLine($"🎊 Match! Today is a holiday: {holidayName}");
                return true;
            }
            else
            {
                Console.WriteLine($"✅ Today is not a holiday (next holiday: {holidayName} on {holidayDateText})");
                return false;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"⚠️ Error checking holiday: {ex.Message}");
            // If we can't check holidays, assume it's not a holiday and proceed
            return false;
        }
    }
}
