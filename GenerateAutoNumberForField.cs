using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Remoting.Contexts;
using System.Security.Principal;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using Microsoft.Xrm;

namespace Plugins_D365
{
    public class GenerateAutoNumberForField : IPlugin
    {
        public void Execute(IServiceProvider serviceProvider)
        {
            // get execution context
            IPluginExecutionContext context = (IPluginExecutionContext)serviceProvider.GetService(typeof(IPluginExecutionContext));

            // create organisation service
            IOrganizationServiceFactory serviceFactory = (IOrganizationServiceFactory)serviceProvider.GetService(typeof(IOrganizationServiceFactory));
            IOrganizationService service = serviceFactory.CreateOrganizationService(context.UserId);

            // create trace for plugin log
            ITracingService tracingService = (ITracingService)serviceProvider.GetService(typeof(ITracingService));

            try
            {
                tracingService.Trace("GenerateAutoNumberForField(): Started");

                if (context.MessageName == "Create")
                {
                    if(context.InputParameters.Contains("Target") && context.InputParameters["Target"] is Entity)
                    {
                        Entity accountEntity = (Entity)context.InputParameters["Target"];
                        string custNum = GenerateRandomNumber();
                        tracingService.Trace("GenerateAutoNumberForField(): Customer ID: " + custNum);
                        tracingService.Trace("GenerateAutoNumberForField(): Completed");

                        if (accountEntity.Attributes.Contains("rr_customerid"))
                        {
                            accountEntity["rr_customerid"] = custNum;
                        }
                        else
                        {
                            accountEntity.Attributes.Add("rr_customerid", custNum);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                throw new NotImplementedException("An error occurred while setting Customer ID: " + ex.Message);
            }
        }

        private string GenerateRandomNumber()
        {
            Random random = new Random();
            int num = random.Next(00000, 99999);
            return $"ACT-{num}";
        }
    }
}
