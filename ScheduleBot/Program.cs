using Microsoft.Playwright;
using System.Globalization;

class Program
{
    static async Task Main()
    {
        try
        {
            Console.WriteLine("🚀 Starting EazeWork login bot... (Version 3.1 - Attendance Calendar Check)");

            // Read secrets
            var corpUrl = Environment.GetEnvironmentVariable("CORP_URL");
            var username = Environment.GetEnvironmentVariable("LOGIN_USER");
            var password = Environment.GetEnvironmentVariable("LOGIN_PASS");
            var employeeCode = Environment.GetEnvironmentVariable("EMPLOYEE_CODE");

            // Validate secrets
            if (string.IsNullOrEmpty(corpUrl) || string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                Console.WriteLine("❌ Missing required environment variables (CORP_URL, LOGIN_USER, LOGIN_PASS)!");
                Environment.Exit(1);
            }

            if (string.IsNullOrEmpty(employeeCode))
            {
                Console.WriteLine("❌ Missing required environment variable: EMPLOYEE_CODE");
                Environment.Exit(1);
            }

            Console.WriteLine($"📍 Corp URL: {corpUrl}");
            Console.WriteLine($"👤 Username: {username?.Substring(0, Math.Min(3, username.Length))}***");
            Console.WriteLine($"🆔 Employee Code: {employeeCode}");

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
                    throw new Exception("Login failed: Still on login page with no visible Force Login button");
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

            // Wait for dashboard to load
            await Task.Delay(2000);

            // Click "Load Team Leave Calendar" button
            Console.WriteLine("📅 Loading Team Leave Calendar...");
            var loadCalendarButton = await page.QuerySelectorAsync("#ctl00_ctl00_ctl00_ContentPlace_ContentPlace_MainPageContent_btnLoadTeamLeaveCal");

            if (loadCalendarButton != null)
            {
                await loadCalendarButton.ClickAsync();
                Console.WriteLine("✅ Clicked Load button");

                // Wait for calendar to load
                await Task.Delay(3000);
                await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
            }
            else
            {
                Console.WriteLine("⚠️ Load Team Leave Calendar button not found");
            }

            // Take screenshot after loading calendar
            await page.ScreenshotAsync(new()
            {
                Path = "after-calendar-load.png",
                FullPage = true
            });
            Console.WriteLine("📸 Screenshot taken: after-calendar-load.png");

            // Set rows to 100
            Console.WriteLine("🔢 Setting rows to 100...");
            var rowsDropdown = await page.QuerySelectorAsync("#ctl00_ctl00_ctl00_ContentPlace_ContentPlace_MainPageContent_ewTeamLeaveCal_gv_emp_rpt_ctl08_ddlgv_emp_rptPageSizes");

            if (rowsDropdown != null)
            {
                await rowsDropdown.SelectOptionAsync("100");
                Console.WriteLine("✅ Set rows to 100");

                // Wait for table to reload
                await Task.Delay(3000);
                await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
            }

            // Take screenshot after setting rows
            await page.ScreenshotAsync(new()
            {
                Path = "after-rows-set.png",
                FullPage = true
            });
            Console.WriteLine("📸 Screenshot taken: after-rows-set.png");

            // Check attendance calendar
            Console.WriteLine("🗓️ Checking attendance calendar...");
            bool shouldRecordIn = await CheckAttendanceCalendar(page, employeeCode);

            if (!shouldRecordIn)
            {
                Console.WriteLine("⏭️ Skipping 'Record In-Time' based on attendance calendar (holiday, weekly off, or already marked)");
                Console.WriteLine($"⏰ Completed at: {DateTime.Now:yyyy-MM-dd HH:mm:ss} UTC");
                return;
            }

            // Proceed with Record In-Time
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
                Console.WriteLine("ℹ️ 'Record In-Time' button not found on page");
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

    static async Task<bool> CheckAttendanceCalendar(IPage page, string employeeCode)
    {
        try
        {
            // Get today's date in IST
            var istTimeZone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Kolkata");
            var todayIST = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, istTimeZone);
            var todayDay = todayIST.Day;

            Console.WriteLine($"📅 Today's date (IST): {todayIST:dd/MM/yyyy} - Day: {todayDay}");

            // Find the attendance table
            var attendanceTable = await page.QuerySelectorAsync("#ctl00_ctl00_ctl00_ContentPlace_ContentPlace_MainPageContent_ewTeamLeaveCal_gv_emp_rpt");

            if (attendanceTable == null)
            {
                Console.WriteLine("⚠️ Attendance calendar table not found");
                return true;
            }

            // The table structure has header rows in tbody, not thead
            var tbody = await attendanceTable.QuerySelectorAsync("tbody");
            if (tbody == null)
            {
                Console.WriteLine("⚠️ Table body not found");
                return true;
            }

            // Find the header row with day numbers (second row with class HeaderStyle)
            var allRows = await tbody.QuerySelectorAllAsync("tr");
            Console.WriteLine($"🔍 Found {allRows.Count} total rows in tbody");

            IElementHandle? dayHeaderRow = null;

            foreach (var row in allRows)
            {
                var className = await row.GetAttributeAsync("class");
                if (className != null && className.Contains("HeaderStyle"))
                {
                    // Check if this row has the employee name span or day numbers
                    var firstTh = await row.QuerySelectorAsync("th span");
                    if (firstTh != null)
                    {
                        var text = await firstTh.InnerTextAsync();
                        var spanId = await firstTh.GetAttributeAsync("id");
                        Console.WriteLine($"🔍 HeaderStyle row found - First cell: '{text.Trim()}' (ID: {spanId})");

                        // We want the row with lbl_emp_name (which has day numbers after it)
                        if (spanId != null && spanId.Contains("lbl_emp_name"))
                        {
                            dayHeaderRow = row;
                            Console.WriteLine($"✅ Found day header row");
                            break;
                        }
                    }
                }
            }

            if (dayHeaderRow == null)
            {
                Console.WriteLine("⚠️ Day header row not found");
                return true;
            }

            // Get all header cells
            var headerCells = await dayHeaderRow.QuerySelectorAllAsync("th");
            Console.WriteLine($"🔍 Found {headerCells.Count} header cells");

            int todayColumnIndex = -1;

            // First cell (index 0) is "Employee Name", day numbers start from index 1
            for (int i = 1; i < headerCells.Count; i++)
            {
                var headerSpan = await headerCells[i].QuerySelectorAsync("span");
                if (headerSpan != null)
                {
                    var headerText = await headerSpan.InnerTextAsync();
                    var spanId = await headerSpan.GetAttributeAsync("id");
                    Console.WriteLine($"🔍 Header cell {i}: '{headerText.Trim()}' (ID: {spanId})");

                    if (int.TryParse(headerText.Trim(), out int dayNumber))
                    {
                        if (dayNumber == todayDay)
                        {
                            todayColumnIndex = i;
                            Console.WriteLine($"✅ Found today's column at header index {i} (Day {dayNumber})");
                            break;
                        }
                    }
                }
            }

            if (todayColumnIndex == -1)
            {
                Console.WriteLine($"⚠️ Today's date column ({todayDay}) not found in calendar");
                return true;
            }

            // Now find employee rows (RowStyle class)
            var employeeRows = await tbody.QuerySelectorAllAsync("tr.RowStyle");
            Console.WriteLine($"🔍 Found {employeeRows.Count} employee rows");

            // Find the row for our employee
            IElementHandle? employeeRow = null;
            foreach (var row in employeeRows)
            {
                var nameCell = await row.QuerySelectorAsync("td:first-child span");
                if (nameCell != null)
                {
                    var nameText = await nameCell.GetAttributeAsync("title");
                    if (nameText != null && nameText.Contains(employeeCode, StringComparison.OrdinalIgnoreCase))
                    {
                        employeeRow = row;
                        Console.WriteLine($"✅ Found employee row: {nameText}");
                        break;
                    }
                }
            }

            if (employeeRow == null)
            {
                Console.WriteLine($"❌ Employee with code {employeeCode} not found in calendar");
                throw new Exception($"Employee code '{employeeCode}' not found in attendance calendar");
            }

            // Get all cells in the employee row
            var employeeCells = await employeeRow.QuerySelectorAllAsync("td");
            Console.WriteLine($"🔍 Employee row has {employeeCells.Count} cells");

            if (todayColumnIndex >= employeeCells.Count)
            {
                Console.WriteLine($"⚠️ Column index {todayColumnIndex} out of range (have {employeeCells.Count} cells)");
                return true;
            }

            // Get the cell for today
            var todayCell = employeeCells[todayColumnIndex];
            var todayCellSpan = await todayCell.QuerySelectorAsync("span");

            if (todayCellSpan == null)
            {
                Console.WriteLine("⚠️ Today's cell span not found");
                return true;
            }

            // Get the style attribute and title
            var style = await todayCellSpan.GetAttributeAsync("style");
            var title = await todayCellSpan.GetAttributeAsync("title");

            Console.WriteLine($"📊 Today's cell - Style: {style}");
            Console.WriteLine($"📊 Today's cell - Title: {title}");

            // Check if background color is #C74C4E (Absent - should record in)
            if (style != null && style.Contains("background-color:#C74C4E", StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine("✅ Cell color is #C74C4E (Future) - Should record in-time");
                return true;
            }
            else
            {
                Console.WriteLine($"🚫 Cell color is NOT #C74C4E - Status: {title ?? "Unknown"}");
                Console.WriteLine("⏭️ Skipping record in-time (holiday, weekly off, or already marked)");
                return false;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"⚠️ Error checking attendance calendar: {ex.Message}");
            Console.WriteLine($"Stack trace: {ex.StackTrace}");
            throw; // Re-throw the exception to stop execution
        }
    }
}
