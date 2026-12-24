using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Http;
using System.Web.Mvc;
using System.Web.Optimization;
using System.Web.Routing;
using TutorAiSystem.Tests;

namespace TutorAiSystem
{
    public class WebApiApplication : System.Web.HttpApplication
    {
        protected void Application_Start()
        {
            AreaRegistration.RegisterAllAreas();
            GlobalConfiguration.Configure(WebApiConfig.Register);
            FilterConfig.RegisterGlobalFilters(GlobalFilters.Filters);
            RouteConfig.RegisterRoutes(RouteTable.Routes);
            BundleConfig.RegisterBundles(BundleTable.Bundles);
            MathTemplateEngineMassTest.Run();
            TutorAiSystem.Tests.SolutionRegressionTest.Run();
            MathTemplateEngineSemanticExport.Run(
                @"C:\Temp\MathSemanticCases.tsv"
            );
        }
    }
}
