using System.Globalization;

ApplicationConfiguration.Initialize();
CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.CurrentUICulture;
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.CurrentCulture;

Application.ThreadException += (_, e) =>
{
    Logger.Error(e.Exception);
};

AppDomain.CurrentDomain.UnhandledException += (_, e) =>
{
    if (e.ExceptionObject is Exception ex)
        Logger.Error(ex);
    else
        Logger.Error($"UnhandledException: {e.ExceptionObject}");
};

Application.Run(new TrayAppContext());

