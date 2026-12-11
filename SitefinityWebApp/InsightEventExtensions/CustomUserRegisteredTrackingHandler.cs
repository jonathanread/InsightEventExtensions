using System.Collections.Generic;
using System.Linq;
using System.Runtime.Remoting.Contexts;
using Telerik.DigitalExperienceCloud.Client;
using Telerik.Sitefinity.DataIntelligenceConnector.EventHandlers;
using Telerik.Sitefinity.Security.Claims;
using Telerik.Sitefinity.Security.Events;

namespace SitefinityWebApp.InsightEventExtensions
{
    public class CustomUserRegisteredTrackingHandler : UserRegisteredTrackingHandler
    {
        #region Variables and privates
        //Use a custom contact service to get the current contact and their properties, including email address
        private readonly InsightContactService contactService = new InsightContactService();
        private readonly SitefinityUserService userService = new SitefinityUserService();

        //These are the company/employee domains that we want to track when a guest is being registered by an employee or authenticated user.
        //This is used to determine if the contact who is registering the guest is an employee or not.
        //If they are, then we will send the interaction to both the employee and the guest being registered.
        private static readonly List<string> companyDomains = new List<string> { "@admin.com" };

        //guest registered predicate, this is the interaction label in Insight
        private string guestRegisteredPredicate = "Guest user registered";

        //invited predicate. a employee or authenicated user is inviting a contact/visitor/user to the site, this is the interaction label in Insight
        private string invitedPredicate = "Invited as guest";

        //invited by label used on the contact/user/vistor being invited via the registration form, this is the interaction label in Insight
        private string invitedBy = "By: "; 
        #endregion
        public override List<Interaction> ComposeInteractions(UserRegistered @event)
        {
            //Get the cookie tracking id or the authenicated user id of the current user who is submitting the registration form
            var subject = this.contactService.GetCurrentSubject();

            //For default registrations this is blank on purpose it is the 'value' of the interaction
            var obj = string.Empty;

            //get the if/subject of the user that was created in the registration process so we can send the interaction to them
            //as well, this is the 'value' of the interaction
            var userRegisterIdSubject = @event.UserId.ToString();
            var registeredUser = this.userService.GetUser(userRegisterIdSubject, @event.MembershipProviderName);

            //Get the currently logged in user
            var currentIdentity = ClaimsManager.GetCurrentIdentity();

            if(registeredUser != null && registeredUser.Email != null)
            {
                obj = registeredUser.Email;
            }

            //continue to track for autenticated users but modify the Predicate (label) and don't map the email from the reistration
            //to the user/contact who is filling out the form
            if (currentIdentity.IsAuthenticated)
            {
                return new List<Interaction>() {
                    //Send interaction to the contact who is registering the guest (they are logged in and authenticated)
                    this.InteractionMng.CreateInteraction(guestRegisteredPredicate + " via secured form", obj, subject),
                    //Send interaction to the contact who is being registered as guest
                    this.InteractionMng.CreateInteraction(invitedPredicate, invitedBy + currentIdentity.Name, userRegisterIdSubject)
                };
            }

            //If they are not authenticated, get the contact of the current visitor who is sumbittin the registration form
            var contact = this.contactService.GetContact(subject);

            //if the contact exists and has an email address containing a domain in the list,
            //then we will send the interaction to both the contact who is registering
            //the guest and the contact who is being registered as guest
            if (contact != null && !string.IsNullOrEmpty(contact.Email) && companyDomains.Any(domain => contact.Email.Contains(domain)))
            {
                return new List<Interaction>(){
                    //Send interaction to the contact who is registering the guest (they are logged in and authenticated)
                    this.InteractionMng.CreateInteraction(guestRegisteredPredicate, obj, subject),
                    //Send interaction to the contact who is being registered as guest
                    this.InteractionMng.CreateInteraction(invitedPredicate, invitedBy + contact.Email, userRegisterIdSubject)
                };
            }

            //Do default stuff for anonymous users
            return base.ComposeInteractions(@event);
        }
    }
}