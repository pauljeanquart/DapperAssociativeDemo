# DapperAssociativeDemo

A small .NET 10 MVC app that shows a many-to-many link with **Dapper** and **SQLite**.
Teams and Colors are the two main tables, and the **TeamColors** associative table holds
one row for each team/color pair.

## Run it

You need the .NET 10 SDK.

```powershell
cd C:\_git
git clone https://github.com/pauljeanquart/DapperAssociativeDemo.git
cd DapperAssociativeDemo
dotnet run --project src/DapperAssociativeDemo.Web
```

Then open http://localhost:5077. The database `src/DapperAssociativeDemo.Web/App_Data/teamcolors.db`
is created and filled with 8 sample teams and 12 colors on first run. Delete that file to start over.

Run the tests with:

```powershell
dotnet test DapperAssociativeDemo.slnx
```

## Pages

| Page | What it does |
| --- | --- |
| Home | Counts of teams, colors and TeamColors rows, and the schema |
| Teams | List of teams with their colors as chips; New, Edit, Delete |
| Team details / edit | Name, city, founded year, and a check box per color. Saving replaces the team's TeamColors rows |
| Colors | List of colors with a swatch, hex code and the teams that use it; New, Edit, Delete |
| Color details / edit | Name, hex code (with a color picker), and a check box per team. Saving replaces the color's TeamColors rows |
| Delete (either side) | Removes the row and its TeamColors links; the other side stays |

## Schema

```sql
Teams      (Id, Name, City, FoundedYear)
Colors     (Id, Name, HexCode)
TeamColors (TeamId  REFERENCES Teams(Id)  ON DELETE CASCADE,
            ColorId REFERENCES Colors(Id) ON DELETE CASCADE,
            PRIMARY KEY (TeamId, ColorId))
```

`PRAGMA foreign_keys = ON` is set on every connection, so the cascades and the foreign key checks work.

## Layout

```
DapperAssociativeDemo.slnx
src/DapperAssociativeDemo.Data    Models, schema + seed, TeamRepository, ColorRepository (Dapper)
src/DapperAssociativeDemo.Web     MVC controllers and views
tests/DapperAssociativeDemo.Tests xUnit tests against a temporary SQLite file
```

## The Dapper bits worth a look

- **Reading both sides of the link:** `TeamRepository.GetAll` runs one query,
  `Teams LEFT JOIN TeamColors LEFT JOIN Colors`, and uses Dapper multi-mapping
  (`Query<Team, Color, Team>` with `splitOn: "Id"`) plus a dictionary to fold the repeated
  team rows into one `Team` with a `Colors` list. `ColorRepository` does the same the other way round.
- **Writing the link:** `Create` and `Update` run in a transaction. Update rewrites the parent row,
  deletes its TeamColors rows, then inserts the ticked ones by passing a list to `Execute`
  (Dapper runs the insert once per item).
- **Deleting:** the `ON DELETE CASCADE` foreign keys clear the TeamColors rows.

## How `InsertLinks` inserts several TeamColors rows

`TeamRepository.InsertLinks` (and the same helper in `ColorRepository`) passes a **list** of
`TeamColor` objects as the parameter to Dapper's `Execute`:

```csharp
var links = colorIds.Distinct()
    .Select(colorId => new TeamColor { TeamId = teamId, ColorId = colorId })
    .ToList();

db.Execute("INSERT INTO TeamColors (TeamId, ColorId) VALUES (@TeamId, @ColorId)", links, tx);
```

The SQL is a normal single-row insert. When Dapper sees that the parameter is an `IEnumerable`
(other than a string), it treats it as "run this statement once per item":

1. It builds one command for the SQL and the transaction.
2. For each item in the list, it binds that item's `TeamId` and `ColorId` properties to
   `@TeamId` and `@ColorId` and executes the command.
3. It adds up the rows affected and returns the total.

So a team with 4 colors means 4 single-row `INSERT`s, not one multi-row statement.
They run inside the save's transaction, so they all commit or all roll back together
(the `Linking_to_a_missing_color_fails_and_rolls_back_the_team` test checks this).
With SQLite there is no network round trip per row, so this is quick for lists this size.
If you ever need a single statement, build a multi-row `VALUES (...), (...)` list yourself,
or use a bulk tool for very large loads.
