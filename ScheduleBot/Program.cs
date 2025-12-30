using Microsoft.Playwright;

class Program
{
    static async Task Main()
    {
        // Read secrets
        var corpUrl = Environment.GetEnvironmentVariable("CORP_URL");
        var username = Environment.GetEnvironmentVariable("LOGIN_USER");
        var password = Environment.GetEnvironmentVariable("LOGIN_PASS");

        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new()
        {
            Headless = true
        });

        var context = await browser.NewContextAsync();
        var page = await context.NewPageAsync();

        // Navigate to login page
        await page.GotoAsync("https://www.eazework.com/Login/",
            new() { WaitUntil = WaitUntilState.NetworkIdle });

        // Fill login form
        await page.FillAsync("#txtCorpURL", corpUrl);
        await page.FillAsync("#txtLogin", username);
        await page.FillAsync("#Password", password);

        // Click Login
        await page.ClickAsync("#btnLogin");

        // Wait for navigation / dashboard
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        // Optional validation
        await page.ScreenshotAsync(new()
        {
            Path = "after-login.png",
            FullPage = true
        });

        Console.WriteLine("✅ Login submitted successfully");
    }
}
