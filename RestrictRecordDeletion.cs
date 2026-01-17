using System;
using System.Collections.Generic;
using System.IdentityModel.Metadata;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.SqlServer.Server;
using System.Windows.Controls;
using System.Windows;
using System.Xml.Linq;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using Newtonsoft.Json.Linq;
using System.Workflow.Runtime.Tracking;

namespace Plugins_D365
{
    public class RestrictRecordDeletion : IPlugin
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
                tracingService.Trace("RestrictRecordDeletion(): Started");

                if (context.MessageName == "Delete")
                {
                    if (context.InputParameters.Contains("Target") && context.InputParameters["Target"] is EntityReference)
                    {
                        EntityReference accountEntityRef = (EntityReference)context.InputParameters["Target"];
                        Guid accountid = accountEntityRef.Id;

                        string fetchXml = $@"<?xml version=""1.0"" encoding=""utf-16""?>
                        <fetch version=""1.0"" output-format=""xml-platform"" mapping=""logical"" no-lock=""false"" distinct=""true"">
                          <entity name=""contact"">
                            <attribute name=""contactid"" />
                            <filter type=""and"">
                              <condition attribute=""parentcustomerid"" operator=""eq"" value=""{accountid}"" />
                            </filter>
                          </entity>
                        </fetch>";

                        tracingService.Trace($"FetchXML: {fetchXml}");

                        EntityCollection AccountResults = service.RetrieveMultiple(new FetchExpression(fetchXml));

                        tracingService.Trace($"Number of related contacts: {AccountResults.Entities.Count}");

                        if (AccountResults.Entities.Count > 0)
                        {
                            throw new InvalidPluginExecutionException("You cannot delete this Account because it has related contacts.");
                        }
                    }
                }
            }
            catch (Exception ex) { throw new InvalidPluginExecutionException($"Plugin error: {ex.Message}"); }
        }
    }
}
