using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.NetworkInformation;
using System.Text;
using System.Threading.Tasks;

namespace Plugins_D365
{
    public class CheckPreImagePostImage : IPlugin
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
                if (context.MessageName == "Update")
                {
                    if (context.InputParameters.Contains("Target") && context.InputParameters["Target"] is Entity)
                    {
                        Entity accountEntity = (Entity)context.InputParameters["Target"];
                        Entity preImage = context.PreEntityImages["PreImage"];

                        string accountName = preImage.GetAttributeValue<string>("name");
                        int oldAccountScore = preImage.GetAttributeValue<int>("rr_accountscore");
                        int newAccountScore = accountEntity.Contains("rr_accountscore") ? accountEntity.GetAttributeValue<int>("rr_accountscore") : oldAccountScore;
                        tracingService.Trace("Account Name is:" + accountName);
                        if (newAccountScore < oldAccountScore)
                        {
                            tracingService.Trace($"Account Score decreased from {oldAccountScore} to {newAccountScore}.");

                            // Get account owner and email
                            EntityReference ownerId = accountEntity.Contains("ownerid") ? accountEntity.GetAttributeValue<EntityReference>("ownerid") : preImage.GetAttributeValue<EntityReference>("ownerid");
                            if (ownerId == null)
                            {
                                tracingService.Trace("OwnerId is missing in both Target and Pre-Image. Cannot send email.");
                                return;
                            }

                            tracingService.Trace($"OwnerId found: {ownerId.Id}");

                            // Get the owner's email address 
                            Entity owner = service.Retrieve(ownerId.LogicalName, ownerId.Id, new ColumnSet("internalemailaddress"));
                            if (owner != null && owner.Contains("internalemailaddress"))
                            {
                                string ownerEmail = owner.GetAttributeValue<string>("internalemailaddress");
                                tracingService.Trace("Owner's email address: " + ownerEmail);
                            }
                            else
                            {
                                tracingService.Trace("Owner's email address not found.");
                            }

                            // Create and send email
                            Entity email = new Entity("email");

                            Entity toParty = new Entity("activityparty");
                            toParty["partyid"] = new EntityReference("systemuser", ownerId.Id);
                            toParty["partyobjecttypecode"] = "systemuser";

                            Entity fromParty = new Entity("activityparty");
                            fromParty["partyid"] = new EntityReference("systemuser", context.UserId);
                            fromParty["partyobjecttypecode"] = "systemuser";

                            email["subject"] = $"Account Score Alert: {accountName}";
                            email["description"] = $"Account Score for customer: {accountName} decreased from {oldAccountScore} to {newAccountScore}.";
                            email["to"] = new EntityCollection(new List<Entity> { toParty });
                            email["from"] = new EntityCollection(new List<Entity> { fromParty });
                            email["regardingobjectid"] = accountEntity.ToEntityReference();

                            Guid emailId = service.Create(email);
                            tracingService.Trace($"Email: {emailId}");
                            var sendEmailReq = new Microsoft.Crm.Sdk.Messages.SendEmailRequest
                            {
                                EmailId = emailId,
                                TrackingToken = "",
                                IssueSend = true
                            };
                            service.Execute(sendEmailReq);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                throw new InvalidPluginExecutionException($"Plugin error: {ex.Message}");
            }
        }
    }
}
