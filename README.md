# YADEnum

YADEnum is a C#/.NET based Active Directory enumeration tool built for learning and authorized security testing.

It uses LDAP and .NET's `System.DirectoryServices` API to query and enumerate information from an Active Directory environment.

## Features

- Domain information enumeration
- User enumeration
- Group enumeration
- Computer enumeration
- Direct and nested Domain Admin enumeration
- SPN enumeration
- Identification of user accounts with SPNs for Kerberoasting assessment

## Screenshots

### Main Menu

![Main Menu](screenshots/menu.png)

## Installation

Clone the repository:

```bash
git clone https://github.com/yamish67/YADEnum.git

cd YADEnum

dotnet build
```

## Usage

```bash
dotnet run
```

## Download

Download the latest Windows executable from the [Releases](../../releases) page.

## Disclaimer

- This tool is intended for educational purposes and authorized security testing only.
  
- Do not use it against systems or networks without permission.










