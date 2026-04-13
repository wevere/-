using Nastiks.Models;

namespace Nastiks.Services
{
    public sealed class SessionService
    {
        public UserModel CurrentUser { get; private set; }

        public void SignIn(UserModel user)
        {
            CurrentUser = user;
        }

        public void SignOut()
        {
            CurrentUser = null;
        }
    }
}
