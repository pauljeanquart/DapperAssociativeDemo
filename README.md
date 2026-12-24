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
