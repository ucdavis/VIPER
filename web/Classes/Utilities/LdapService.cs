using System.DirectoryServices.Protocols;
using System.Net;
using System.Runtime.Versioning;
using Viper.Areas.Directory.Models;

namespace Viper.Classes.Utilities
{
    [SupportedOSPlatform("windows")]
    public static class LdapService
    {
        private static readonly NLog.Logger _logger = NLog.LogManager.GetCurrentClassLogger();

        // A search runs per call site, so an unconfigured credential would log
        // once per lookup; guard so it's recorded at most once.
        private static int _missingCredentialLogged;

        private const string _ldapUsername = "UID=vetmed,OU=Special Users,DC=ucdavis,DC=edu";
        private const string _ldapServer = "ldap.ucdavis.edu";
        private const string _ldapStart = "OU=People,DC=ucdavis,DC=edu";
        private const int _ldapSSLPort = 636;

        private static readonly string[] personAttributes =
        {
            "givenName","sn","middlename","ou","mail","telephoneNumber","mobile","postalAddress",
            "ucdStudentLevel","labeledUri","title","uid","ucdPersonPIDM","ucdPersonIAMID","employeeNumber",
            "ucdStudentSID","ucdPersonUUID","eduPersonNickname","ucdPersonAffiliation","displayname"
        };

        private static SearchResponse? SearchLdap(string searchFilter)
        {
            var cred = HttpHelper.GetSetting<string>("Credentials", "UCDavisDirectoryLDAP");
            if (string.IsNullOrWhiteSpace(cred))
            {
                // The bind would fail without a service account password; skip the
                // doomed connection so unit tests and unconfigured environments don't
                // reach the live LDAP host (Dev/test have no credential configured).
                if (Interlocked.Exchange(ref _missingCredentialLogged, 1) == 0)
                {
                    _logger.Warn("LDAP lookup skipped: Credentials:UCDavisDirectoryLDAP is not configured.");
                }
                return null;
            }

            var ldapIdentifier = new LdapDirectoryIdentifier(_ldapServer, _ldapSSLPort);
            using var lc = new LdapConnection(ldapIdentifier,
                    new NetworkCredential(_ldapUsername, cred),
                    AuthType.Basic);
            lc.SessionOptions.ProtocolVersion = 3;
            lc.SessionOptions.SecureSocketLayer = true;
            lc.Bind();

            var searchRequest = new SearchRequest(_ldapStart, searchFilter, SearchScope.Subtree, personAttributes);
            var response = (SearchResponse)lc.SendRequest(searchRequest);
            return response;
        }

        /// <summary>
        /// Get users for display: searching by name, cn, or samAccountName
        /// </summary>
        /// <param name="search">Searches all fields (phone number, SN, given name, UID, CN, mail) for this value</param>
        /// <returns>List of Users</returns>
        public static List<LdapUserContact> GetUsersContact(string search)
        {
            List<LdapUserContact> users = new();
            string? filter = BuildUsersContactFilter(search);
            if (filter == null) return users;
            var results = SearchLdap(filter);
            if (results == null) return users;

            foreach (SearchResultEntry entry in results.Entries)
            {
                users.Add(new LdapUserContact(entry));
                if (users.Count >= 100)
                {
                    break;
                }
            }
            return SortUsersContact(users);
        }


        /// <summary>
        /// Look up User by its iamID
        /// </summary>
        /// <param name="id">iamID for looking up user</param>
        /// <returns>LdapUserContact</returns>
        public static LdapUserContact? GetUserByID(string? id)
        {
            string? filter = BuildUserByIDFilter(id);
            if (filter == null) return null;
            var results = SearchLdap(filter);
            if (results == null) return null;
            if (results.Entries.Count > 0)
            {
                return new LdapUserContact(results.Entries[0]);
            }
            return null;
        }

        internal static string? BuildUsersContactFilter(string? search)
        {
            if (string.IsNullOrWhiteSpace(search)) return null;
            var escaped = LdapFilter.Escape(search);
            return string.Format("(|(telephoneNumber=*{0})(sn={0}*)(givenName={0}*)(uid={0}*)(cn={0})(mail={0}*))", escaped);
        }

        internal static string? BuildUserByIDFilter(string? id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            var escaped = LdapFilter.Escape(id);
            return string.Format("(ucdpersoniamid = {0})", escaped);
        }

        //Sort users by description first, or sam account name
        private static List<LdapUserContact> SortUsersContact(List<LdapUserContact> users)
        {
            users.Sort((a, b) => a.DisplayName == b.DisplayName
                ? string.Compare(a.Sn, b.Sn, StringComparison.OrdinalIgnoreCase)
                : string.Compare(a.DisplayName, b.DisplayName, StringComparison.OrdinalIgnoreCase));
            return users;
        }
    }
}

