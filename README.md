# TaskTracker

A web-based task tracker built with ASP.NET Core. It stores tasks in `tasks.json` in the working directory.

## Run locally

Install the .NET 10 SDK, then run from the project directory:

```sh
dotnet run
```

Open the URL printed in the terminal (typically `http://localhost:5000` or `https://localhost:5001`).

To use a specific local URL:

```sh
dotnet run --urls http://localhost:5078
```

Then open `http://localhost:5078`. The ASP.NET server serves the website and its task API; Live Server alone cannot run the task features.

## Features

- Add, edit, complete, reopen, search, and delete tasks
- Set due dates and Low/Medium/High priorities
- Filter tasks by status and view completion progress
- Clear completed tasks
- Persist tasks to JSON using atomic saves
