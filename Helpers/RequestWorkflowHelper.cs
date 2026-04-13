using System.Collections.Generic;
using System.Linq;

namespace Nastiks.Helpers
{
    public static class RequestWorkflowHelper
    {
        private static readonly Dictionary<string, string[]> AllowedTransitions = new Dictionary<string, string[]>
        {
            { Catalogs.RequestStatusNew, new[] { Catalogs.RequestStatusAccepted, Catalogs.RequestStatusRejected } },
            { Catalogs.RequestStatusAccepted, new[] { Catalogs.RequestStatusInProgress, Catalogs.RequestStatusWaiting, Catalogs.RequestStatusRejected } },
            { Catalogs.RequestStatusInProgress, new[] { Catalogs.RequestStatusWaiting, Catalogs.RequestStatusCompleted, Catalogs.RequestStatusRejected } },
            { Catalogs.RequestStatusWaiting, new[] { Catalogs.RequestStatusInProgress, Catalogs.RequestStatusCompleted, Catalogs.RequestStatusRejected } },
            { Catalogs.RequestStatusCompleted, new string[0] },
            { Catalogs.RequestStatusRejected, new string[0] }
        };

        public static IReadOnlyList<string> GetAllowedStatuses(string currentStatus, string userRole, bool isAssignedExecutor)
        {
            if (string.IsNullOrWhiteSpace(currentStatus))
            {
                return Catalogs.RequestStatuses.ToList();
            }

            if (userRole == Catalogs.RoleAdministrator || userRole == Catalogs.RoleDispatcher)
            {
                return AllowedTransitions.ContainsKey(currentStatus)
                    ? AllowedTransitions[currentStatus].ToList()
                    : new List<string>();
            }

            if (userRole == Catalogs.RoleTechnician && isAssignedExecutor)
            {
                if (currentStatus == Catalogs.RequestStatusAccepted)
                {
                    return new[] { Catalogs.RequestStatusInProgress, Catalogs.RequestStatusWaiting };
                }

                if (currentStatus == Catalogs.RequestStatusInProgress || currentStatus == Catalogs.RequestStatusWaiting)
                {
                    return new[] { Catalogs.RequestStatusInProgress, Catalogs.RequestStatusWaiting, Catalogs.RequestStatusCompleted };
                }
            }

            return new List<string>();
        }

        public static bool IsTransitionAllowed(string oldStatus, string newStatus, string userRole, bool isAssignedExecutor)
        {
            if (oldStatus == newStatus)
            {
                return true;
            }

            var allowedStatuses = GetAllowedStatuses(oldStatus, userRole, isAssignedExecutor);
            return allowedStatuses.Contains(newStatus);
        }
    }
}
