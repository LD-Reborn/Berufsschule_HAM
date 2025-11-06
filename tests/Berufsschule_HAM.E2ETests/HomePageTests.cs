using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using System.Diagnostics;

namespace Berufsschule_HAM.E2ETests;

public class HomePageTests : IDisposable
{
    private readonly ChromeDriver _driver;
    public string serverUrl;
    public Process serverProcess;

    public HomePageTests()
    {
        serverUrl = "http://localhost:5275";
        Task<Process> app = Helper.AppHelper.StartApp(serverUrl);

        var options = new ChromeOptions();
        //options.AddArgument("--headless");
        _driver = new ChromeDriver(options);
        serverProcess = app.Result;
    }

    [Fact]
    public void HomePage_ShouldShowLoginPage()
    {
        _driver.Navigate().GoToUrl(serverUrl);
        IWebElement loginForm = _driver.FindElement(By.CssSelector("form[action=\"/Home/Login\"]"));
        Assert.True(loginForm.Displayed);
    }

    public void Dispose()
    {
        _driver.Quit();
        serverProcess.Close();
    }
}
