using EmployeeApp.Application.Common;
using EmployeeApp.Application.Services;
using EmployeeApp.ConsoleApp;
using EmployeeApp.Infrastructure.Repositories;

// Invariant culture keeps number/date formatting identical on every machine (reproducible output).
System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;

// Manual composition root for the console app (the Web API uses the built-in DI container instead).
var store = InMemoryStore.CreateSeeded();
var employeeRepo = new InMemoryEmployeeRepository(store);
var departmentRepo = new InMemoryDepartmentRepository(store);
var employeeService = new EmployeeService(employeeRepo, departmentRepo, new SystemClock());
var departmentService = new DepartmentService(departmentRepo);

using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;   // keep the process alive so we can shut down cleanly
    cts.Cancel();
};

var menu = new ConsoleMenu(employeeService, departmentService, employeeRepo, Console.In, Console.Out,
                           exportDelayPerRow: TimeSpan.FromMilliseconds(300));
await menu.RunAsync(cts.Token);
