using System;
using System.Activities.Statements;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using System.Text.RegularExpressions;

namespace Plugins_D365
{
    public class EmailPhoneValidator : IPlugin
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
                tracingService.Trace("EmailPhoneValidator(): Started");

                if(context.MessageName == "Create" || context.MessageName == "Update")
                {
                    if (context.InputParameters.Contains("Target") && context.InputParameters["Target"] is Entity)
                    {
                        Entity contactEntity = (Entity)context.InputParameters["Target"];

                        if (contactEntity.LogicalName == "contact")
                        {
                            if (contactEntity.Attributes.Contains("emailaddress1"))
                            {
                                string email = contactEntity["emailaddress1"].ToString();

                                if (!isValidEmail(email))
                                {
                                    throw new InvalidPluginExecutionException("Invalid email address");
                                }
                            }
                            if (contactEntity.Attributes.Contains("telephone1"))
                            {
                                string phone = contactEntity["telephone1"].ToString();

                                if (!isValidPhone(phone))
                                {
                                    throw new InvalidPluginExecutionException("Invalid phone number");
                                }
                            }
                        }

                    }
                }
            }
            catch (Exception ex)
            {
                throw new InvalidPluginExecutionException($"Plugin error: {ex.Message}");
            }
        }
        private bool isValidEmail(string email)
        {
            string emailPattern = @"^[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}$";
            return Regex.IsMatch(email, emailPattern);
        }
        private bool isValidPhone(string phone)
        {
            string phonePattern = @"^[1-9]\d{9}$";
            return Regex.IsMatch(phone, phonePattern);
        }
    }
}
