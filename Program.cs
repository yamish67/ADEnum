using System;
using System.Collections.Generic;
using System.DirectoryServices;

class Program
{
    // =========================================================
    // RootDSE / Base DN
    // =========================================================

    static string GetBaseDn()
    {
        DirectoryEntry root =
            new DirectoryEntry("LDAP://RootDSE");

        string? baseDN =
            root.Properties["defaultNamingContext"].Value?.ToString();

        if (baseDN == null)
        {
            throw new Exception(
                "Could not find default naming context."
            );
        }

        return baseDN;
    }


    // =========================================================
    // Convert Base DN to Domain Name
    // Example: DC=corp,DC=local -> corp.local
    // =========================================================

    static string GetDomainName(string dn)
    {
        string[] parts = dn.Split(',');

        List<string> domainParts =
            new List<string>();

        foreach (string part in parts)
        {
            if (part.StartsWith(
                "DC=",
                StringComparison.OrdinalIgnoreCase))
            {
                domainParts.Add(part.Substring(3));
            }
        }

        return string.Join(".", domainParts);
    }


    // =========================================================
    // Get AD Property
    // =========================================================

    static string GetProperty(
        SearchResult result,
        string propertyName)
    {
        if (!result.Properties.Contains(propertyName))
        {
            return "";
        }

        return result.Properties[propertyName][0]?.ToString()
               ?? "";
    }


    // =========================================================
    // User Enumeration
    // =========================================================

    static void GetUsers()
    {
        string baseDN = GetBaseDn();

        DirectoryEntry domain =
            new DirectoryEntry($"LDAP://{baseDN}");

        DirectorySearcher searcher =
            new DirectorySearcher(domain);

        searcher.Filter =
            "(&(objectCategory=person)(objectClass=user))";

        SearchResultCollection results =
            searcher.FindAll();

        foreach (SearchResult result in results)
        {
            string username =
                GetProperty(result, "sAMAccountName");

            string displayName =
                GetProperty(result, "displayName");

            string description =
                GetProperty(result, "description");

            Console.WriteLine(
                $"Username:     {username}"
            );

            Console.WriteLine(
                $"Display Name: {displayName}"
            );

            Console.WriteLine(
                $"Description:  {description}"
            );

            Console.WriteLine(
                "=============================="
            );
        }
    }


    // =========================================================
    // Group Enumeration
    // =========================================================

    static void GetGroups()
    {
        string baseDN = GetBaseDn();

        DirectoryEntry domain =
            new DirectoryEntry($"LDAP://{baseDN}");

        DirectorySearcher searcher =
            new DirectorySearcher(domain);

        searcher.Filter =
            "(&(objectClass=group)(objectCategory=group))";

        SearchResultCollection results =
            searcher.FindAll();

        foreach (SearchResult result in results)
        {
            if (result.Properties.Contains("cn"))
            {
                Console.WriteLine(
                    result.Properties["cn"][0]
                );
            }
        }
    }


    // =========================================================
    // Computer Enumeration
    // =========================================================

    static void GetComputers()
    {
        string baseDN = GetBaseDn();

        DirectoryEntry domain =
            new DirectoryEntry($"LDAP://{baseDN}");

        DirectorySearcher searcher =
            new DirectorySearcher(domain);

        searcher.Filter =
            "(objectClass=computer)";

        SearchResultCollection results =
            searcher.FindAll();

        foreach (SearchResult result in results)
        {
            Console.WriteLine(
                "=============================="
            );

            if (result.Properties.Contains(
                "sAMAccountName"))
            {
                Console.WriteLine(
                    $"Computer Name: {result.Properties["sAMAccountName"][0]}"
                );
            }

            if (result.Properties.Contains(
                "operatingSystem"))
            {
                Console.WriteLine(
                    $"Operating System: {result.Properties["operatingSystem"][0]}"
                );
            }

            Console.WriteLine(
                "=============================="
            );

            Console.WriteLine();
        }
    }


    // =========================================================
    // Domain Admin Enumeration
    // =========================================================

    static void GetDomainAdmins()
    {
        string baseDN = GetBaseDn();

        DirectoryEntry domain =
            new DirectoryEntry($"LDAP://{baseDN}");


        // -----------------------------------------------------
        // Direct Domain Admins
        // -----------------------------------------------------

        DirectorySearcher searcher =
            new DirectorySearcher(domain);

        searcher.Filter =
            $"(&(objectClass=user)(memberOf=CN=Domain Admins,CN=Users,{baseDN}))";

        SearchResultCollection results =
            searcher.FindAll();

        Console.WriteLine(
            "Direct Domain Admins"
        );

        Console.WriteLine(
            "=============================="
        );

        foreach (SearchResult result in results)
        {
            if (result.Properties.Contains(
                "sAMAccountName"))
            {
                Console.WriteLine(
                    result.Properties["sAMAccountName"][0]
                );
            }
        }

        Console.WriteLine();


        // -----------------------------------------------------
        // Find Domain Admins Group
        // -----------------------------------------------------

        DirectorySearcher groupSearcher =
            new DirectorySearcher(domain);

        groupSearcher.Filter =
            "(&(objectClass=group)(cn=Domain Admins))";

        SearchResult? group =
            groupSearcher.FindOne();

        if (group == null)
        {
            Console.WriteLine(
                "Domain Admins group not found."
            );

            return;
        }


        // -----------------------------------------------------
        // Get Domain Admins DN
        // -----------------------------------------------------

        string groupDN =
            group.Properties["distinguishedName"][0]
            .ToString()!;


        // -----------------------------------------------------
        // Find Nested Domain Admins
        // -----------------------------------------------------

        Console.WriteLine(
            "Nested Domain Admins"
        );

        Console.WriteLine(
            "=============================="
        );

        GetNestedAdmins(
            domain,
            groupDN
        );
    }


    // =========================================================
    // Recursive Nested Group Enumeration
    // =========================================================

    static void GetNestedAdmins(
        DirectoryEntry domain,
        string groupDN)
    {
        DirectorySearcher searcher =
            new DirectorySearcher(domain);

        searcher.Filter =
            $"(distinguishedName={groupDN})";

        SearchResult? group =
            searcher.FindOne();

        if (group == null)
        {
            return;
        }

        if (!group.Properties.Contains("member"))
        {
            return;
        }


        foreach (string memberDN
            in group.Properties["member"])
        {
            DirectorySearcher memberSearcher =
                new DirectorySearcher(domain);

            memberSearcher.Filter =
                $"(distinguishedName={memberDN})";

            SearchResult? member =
                memberSearcher.FindOne();

            if (member == null)
            {
                continue;
            }


            // -------------------------------------------------
            // User
            // -------------------------------------------------

            if (member.Properties["objectClass"]
                .Contains("user"))
            {
                if (member.Properties.Contains(
                    "sAMAccountName"))
                {
                    Console.WriteLine(
                        $"Nested Admin: {member.Properties["sAMAccountName"][0]}"
                    );
                }
            }


            // -------------------------------------------------
            // Nested Group
            // -------------------------------------------------

            else if (member.Properties["objectClass"]
                .Contains("group"))
            {
                if (member.Properties.Contains("cn"))
                {
                    Console.WriteLine(
                        $"Nested Group: {member.Properties["cn"][0]}"
                    );
                }

                GetNestedAdmins(
                    domain,
                    memberDN
                );
            }
        }
    }


    // =========================================================
    // SPN Enumeration
    // =========================================================

    static void GetSpn()
    {
        string baseDN = GetBaseDn();

        DirectoryEntry domain =
            new DirectoryEntry($"LDAP://{baseDN}");

        DirectorySearcher searcher =
            new DirectorySearcher(domain);

        searcher.Filter =
            "(&(servicePrincipalName=*)(|(objectClass=user)(objectClass=computer)))";

        SearchResultCollection results =
            searcher.FindAll();


        // -----------------------------------------------------
        // All Accounts With SPNs
        // -----------------------------------------------------

        Console.WriteLine(
            "Accounts With SPNs"
        );

        Console.WriteLine(
            "=============================="
        );

        foreach (SearchResult result in results)
        {
            if (result.Properties.Contains(
                "sAMAccountName"))
            {
                Console.WriteLine(
                    result.Properties["sAMAccountName"][0]
                );
            }
        }


        // -----------------------------------------------------
        // Potential Kerberoastable Users
        // -----------------------------------------------------

        Console.WriteLine();

        Console.WriteLine(
            "Potential Kerberoastable Users"
        );

        Console.WriteLine(
            "=============================="
        );

        foreach (SearchResult result in results)
        {
            if (result.Properties["objectClass"]
                .Contains("user"))
            {
                if (result.Properties.Contains(
                    "sAMAccountName"))
                {
                    Console.WriteLine(
                        result.Properties["sAMAccountName"][0]
                    );
                }
            }
        }
    }


    // =========================================================
    // Main Menu
    // =========================================================

    static void Main()
    {
        while (true)
        {
            Console.Clear();

            Console.WriteLine(
                "=============================="
            );

            Console.WriteLine(
                "            ADEnum"
            );

            Console.WriteLine(
                "=============================="
            );

            Console.WriteLine();

            Console.WriteLine(
                "[1] Domain Information"
            );

            Console.WriteLine(
                "[2] Enumerate Users"
            );

            Console.WriteLine(
                "[3] Enumerate Groups"
            );

            Console.WriteLine(
                "[4] Enumerate Computers"
            );

            Console.WriteLine(
                "[5] Domain Admins"
            );

            Console.WriteLine(
                "[6] SPN Enumeration"
            );

            Console.WriteLine(
                "[0] Exit"
            );

            Console.WriteLine();

            Console.Write(
                "Select an option: "
            );

            string? choice =
                Console.ReadLine();


            // -------------------------------------------------
            // Exit
            // -------------------------------------------------

            if (choice == "0")
            {
                break;
            }


            // -------------------------------------------------
            // Execute selected function
            // -------------------------------------------------

            try
            {
                if (choice == "1")
                {
                    Console.WriteLine();

                    string dn =
                        GetBaseDn();

                    string domain =
                        GetDomainName(dn);

                    Console.WriteLine(
                        $"Base DN: {dn}"
                    );

                    Console.WriteLine(
                        $"Domain:  {domain}"
                    );
                }

                else if (choice == "2")
                {
                    Console.WriteLine();
                    Console.WriteLine(
                        "User enumeration selected."
                    );

                    Console.WriteLine();

                    GetUsers();
                }

                else if (choice == "3")
                {
                    Console.WriteLine();
                    Console.WriteLine(
                        "Group enumeration selected."
                    );

                    Console.WriteLine();

                    GetGroups();
                }

                else if (choice == "4")
                {
                    Console.WriteLine();
                    Console.WriteLine(
                        "Computer enumeration selected."
                    );

                    Console.WriteLine();

                    GetComputers();
                }

                else if (choice == "5")
                {
                    Console.WriteLine();
                    Console.WriteLine(
                        "Domain Admin enumeration selected."
                    );

                    Console.WriteLine();

                    GetDomainAdmins();
                }

                else if (choice == "6")
                {
                    Console.WriteLine();
                    Console.WriteLine(
                        "SPN enumeration selected."
                    );

                    Console.WriteLine();

                    GetSpn();
                }

                else
                {
                    Console.WriteLine();
                    Console.WriteLine(
                        "Invalid option."
                    );
                }
            }

            // -------------------------------------------------
            // Handle AD / LDAP Errors
            // -------------------------------------------------

            catch (Exception ex)
            {
                Console.WriteLine();

                Console.WriteLine(
                    "[!] Active Directory query failed."
                );

                Console.WriteLine(
                    $"[!] {ex.Message}"
                );

                Console.WriteLine();

                Console.WriteLine(
                    "Possible reasons:"
                );

                Console.WriteLine(
                    "- Machine is not connected to an AD domain."
                );

                Console.WriteLine(
                    "- Domain Controller is unreachable."
                );

                Console.WriteLine(
                    "- LDAP connection failed."
                );
            }


            // -------------------------------------------------
            // Return to Menu
            // -------------------------------------------------

            Console.WriteLine();

            Console.WriteLine(
                "Press any key to return to menu..."
            );

            Console.ReadKey();
        }
    }
}