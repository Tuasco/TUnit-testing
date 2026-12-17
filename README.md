# TUnit, the underdog C# unit testing suite

## TL;DR

TUnit is a C# testing framework built on Microsoft.Testing.Platform (MTP) that is designed for speed: it supports Native AOT, uses source generation instead of reflection where possible, and runs tests in parallel by default. In a small benchmark of an ASP.NET Core Todo API (10 tests, identical across frameworks), it was only slightly faster than xUnit in real time (~100ms, about 1.7s total) and used more CPU time. Each TUnit test gets its own isolated app factory and in-memory database, so parallelism stays safe. The gains are modest here because this test setup is JIT-based and doesn't use TUnit's full strengths. Stronger comparisons can be found on TUnit's own website and trusted.

## Introduction

### The JIT vs AOT duality

C# and [dotnet](https://dotnet.microsoft.com/en-us/) (the C# SDK and runtime), at least by default, are all about **JIT**. It stands for Just In Time and refers to a compilation and execution philosophy that turns C# into something halfway between a compiled and a parsed programming language *[1]*.

It works as follows:
- Compile the code down to IR (Intermediate Representation)
- Actually run your IR with a runtime - which is dotnet for C#.
- During runtime, hotpaths - code that is frequently executed - is compiled down to binary and kept in memory to be executed directly the next time.

This keeps C# fast to both compile and to execute and allows to simply and efficiently provide features like reflection and garbage collection.

C# is also capable of **Native AOT** (Ahead Of Time) compilation, producing self-sufficient binary files. *"Publishing your app as Native AOT produces an app that's self-contained and that has been ahead-of-time (AOT) compiled to native code. Native AOT apps have faster startup time and smaller memory footprints. These apps can run on machines that don't have the .NET runtime installed." [2]*.

When you need high-performance computation, you need to use specific features of C#. For instance, **stackalloc** - a declaration keywork that allows you to store an object on the stack and bypass the Garbage Collector *[3]*. AOT is also an example, we will be diving into a couple others next.

### Source Generation

An important feature that slows things down and is incompatible with AOT is **reflection** - *"No runtime code generation, for example, `System.Reflection.Emit`" [2]* - heavily used in C# especially in Testing.

This incompatibility has been solved for a long time however with **Source Generation**. It can be used to achieve the same goals but does everything at compile time, as opposed to reflection at run time *[4]*.

Although this technique has exited for a long time (since dotnet 5, which came out in November 2020), it is sadly not yet adopted by Testing platforms, at least as the default behaviour. We will prove this later by comparing the usage of different testing frameworks and their versions.

### The thread pool

One of C#'s strengths is its thread pool. It is a very powerful and easy-to-use feature that allows you to run functions concurrently or in parallel using **`async`** and **`await`** without worrying too much about thread safety and scaling *[5]*. This core feature also applies when using Native AOT.

### Testing platforms

Unlike testing frameworks that help you define your tests, testing platforms manage the **testing environment**. They let you *[6]*:
- Host the tests on one process
- Control the testing process
- Expose tests to the IDE (works amazingly well with Visual Studio and JetBrains Rider).

Historically, **VSTest** is THE official and viable testing platform for C#. Since the shift to dotnet Core in 2016, this platform started showing shortcomings. **MTP** was later created in 2024 to replace it. It added diagnostics, lowered overheads, added controls and options but most importantly added Native AOT support *[7]*.

### TUnit

Let's review the elements we've introduced so far, and figure out how TUnit finds its place amongst it all *[8]*.

If you want your C# application to be fast, lightweight and native (you do not need to install a program to run your app, in this case dotnet), you want to avoid using some features, mostly JIT - *"The benefit of Native AOT is most significant for [...] hyper-scale services" [2]* - and reflection. You also want to parallelise using `async` and `await` and Tasks, which is very easy in C# (in my opinion even easier than in Go).

With MTP, you can now natively compile your tests to run them faster. Tests have a short execution time compared to other programs and rarely change, which lowers the value JIT brings in as they do not often recompile. MTP also has a single dependency which reduces the amount of recompilations over time and library updates *[7]*.

Surprisingly, big testing frameworks in C# were or still are stuck to VSTest until mid 2025 - which was when NUnit and xUnit fully supported MTP. Even then, it is still an opt-in feature, and they still can't or don't use features like native AOT or parallelisation (at least by default). This is where [TUnit](https://tunit.dev/) comes in *[8]*.

In the next section, we will see how TUnit utilises these features to improve testing performance.


## Testing in C#

### Dependency Injection and mocking

*".NET supports the dependency injection (DI) software design pattern [...]. Dependency injection in .NET is a built-in part of the framework" [9]*.

[Dependency Injection](https://www.youtube.com/watch?v=J1f5b4vcxCQ) is definitely a core pattern in C#. Not as much as Java and its `FeatureAbstractFactoryProviderFactory` though 👀.

Let's take an example and work from it. Suppose we have a good old **Todo Web API**, without authentication. Let's only say we have a couple of endpoints to implement basic CRUD operations:
- \[GET\] `/api/{guid}` to get an element
- \[GET\] `/api/all/{window}` to get a list of 50 elements in window (0 means elements 1-50, 1 means 51-100, etc)
- \[POST\] `/api/new` to create a new element
- \[PATCH\] `/api/{guid}` to update an element
- \[DELETE\] `/api/{guid}` to remove an element

A proposed implementation of such an app can be found in this repo under the [Api](https://github.com/Tuasco/TUnit-testing/tree/main/Api) folder.

In [ApiController.cs](https://github.com/Tuasco/TUnit-testing/tree/main/Api), you can find a class that takes arguments:

```csharp
public class ApiController(DatabaseContext db) : ControllerBase
{
    ...
}
```

This is syntax sugar for Dependency Injection. *"In ASP.NET Core, services such as the DB context must be registered with the dependency injection (DI) container. The container provides the service" [10]*.

Although it isn't the case here, you can see an injected type as an interface. It exposes the methods, properties and other objects it contains but not their implementation details. For a relational database, you will always have *Add*, *Delete*, *Find*, *Where*, and other such operations. DatabaseContext promises you these, but do not tell you how they are implemented. In practice, behind this abstraction could sit *SQLite*, *PostgreSQL*, *SqlServer*, *an In-Memory database* or anything else.

**This is perfect for mocking**: In a test bench, you don't want to use your production database. You might to use another type of database. This makes it trivially easy.

### The test plan

Let's start by defining what we want to test. For each endpoint, we will write two tests: a **happy path** where everything goes right, and a **sad path** where something goes wrong. These ten tests will be implemented identically in each framework (xUnit, TUnit, ...) so we can compare them on equal footing.

#### \[GET\] `/api/{guid}` — get an element
- **Happy path**: Get_ExistingTodo_Returns200WithBody()
- **Sad path**: Get_UnknownTodo_Returns204()

#### \[GET\] `/api/all/{window}` — list elements
- **Happy path**: GetAll_WindowZero_Returns50TodosInOrder()
- **Sad path**: GetAll_WindowBeyondData_Returns200WithEmptyList()

#### \[POST\] `/api/new` — create an element
- **Happy path**: Create_ValidTodo_Returns200AndPersists()
- **Sad path**: Create_TitleTooLong_Returns400()

#### \[PATCH\] `/api/{guid}` — update an element
- **Happy path**: Update_ExistingTodo_Returns200WithUpdatedValues()
- **Sad path**: Update_UnknownTodo_Returns204()

#### \[DELETE\] `/api/{guid}` — remove an element
- **Happy path**: Delete_ExistingTodo_Returns200AndRemovesIt()
- **Sad path**: Delete_UnknownTodo_Returns204()

For each tested framework we will create a new project with the naming template `[Framework_Name]Tests` and create one file per API endpoint. We should end up with at least 5 files and at least 2 methods (the happy and sad path tests) per file.

We will also follow some sort of recognised documentation for each implemented framework.

### XUnit

XUnit is one of the industry standards when it comes to C# testing. It is the go-to framework (probably along with NUnit), even used in testing in C# books and literature *[11]*.

The default pattern is to start a fresh application [TodoApiFactory.cs](https://github.com/Tuasco/TUnit-testing/blob/main/XUnitTests/TodoApiFactory.cs) per test class. This is what has been done here. In the constructor of each test class, a new WebHost is created (which is basically equivalent to a new app instance) and uses a new Guid, meaning a brand new in-memory database *[12]*.

Since xUnit instantiates a new test class for each `Fact` in it (thus executing the constructor), it effectively restarts the app for each test. This is particularly slow, although it has the benefit of starting fresh for every test.

### TUnit

The project structure mirrors the xUnit one: [TUnitTests/](https://github.com/Tuasco/TUnit-testing/tree/main/TUnitTests) contains the same five endpoint files with the same ten test methods. The assertion style is the main surface difference:

```csharp
[Fact]            -> [Test]
Assert.Equal(...) -> await Assert.That(x).IsEqualTo(y)
```

The lifecycle is where the two frameworks diverge. In TUnit, a `[ClassDataSource<T>]` attribute injects a dependency into the test class. With the default `SharedType.None`, *"Classes are `new`ed up for each test within their class" [13]*, or in other words **new instance of that dependency for every single test** — exactly what we want here.

Each test therefore gets its own [TodoApiFactory.cs](https://github.com/Tuasco/TUnit-testing/blob/main/TUnitTests/TodoApiFactory.cs), its own fresh `Guid`-keyed InMemory database, and its own `HttpClient`. No shared mutable state for the parallel runner to trip over.

Because TUnit runs tests in parallel by default, sharing one factory across a class and wiping the database between tests would be flaky — two tests could reset and seed the same DB at the same time. The per-test factory pattern trades some startup cost for correctness under parallelism.

One practical difference is how you invoke the tests. TUnit projects are executables that host themselves via Microsoft.Testing.Platform, so the natural command is:

```bash
dotnet run --project TUnitTests/TUnitTests.csproj
```

`dotnet test` can run MTP projects too, but on the .NET 10+ SDK it requires a solution-level `global.json` opting into the MTP runner. That would break the VSTest-based `XUnitTests` project sitting in the same solution, so we stick to `dotnet run` for TUnit here.

Also note that the tests are run **JIT, not Native AOT** in this instance. The reason is that each test needs a `TestWebApplicationFactory`, which is TUnit"s version of `WebApplicationFactory` *[14]* under the hood relies a lot on reflection (it does have factory in the name), unavailable for AOT. You might ask why not use it to its full capabilities and choose a project that can be tested with AOT, and there are two reasons:
- I am most familiar with writing web apps, so that's what I went with.
- This is an apples to apples comparison. In the xUnit tests, one faster pattern would be to inject one `WebApplicationFactory` and reset the database before each test, which when tested in local was faster than the current implementation. The main differences in the tests is the use of MTP for TUnit versus VSTest for xUnit, which shouldn't make much of a difference, and the full parallelisation offered by TUnit.

### Quick comparison

With all the arguments towards TUnit given above, I sincerely thought that it would be at least twice faster than xUnit. To be fair, TUnit isn't at all used in at its full potential, or in one of its thriving use cases.

One can also find the results of a more complete and up-to-date comparison on TUnit's website, which offers an open-source implementation of a comparison between TUnit and other frameworks (including xUnit v3 with Native AOT and MTP) *[15]*.

As per my observations, TUnit ended up being about 100ms faster in real-world time (around the 1.7s mark). In CPU time, TUnit took 10s in comparison to xUnit's 6s. The results have been obtained by taking the average of three runs in the same controllable conditions (open applications, power mode and temperature).

## Parallelisation of tests

### Research findings

*"Issues regarding asynchronicity and concurrency appear to be the leading causes of flaky tests" [16]*.

Particularly, **Concurrency** and **Asynchronous Wait** are most common. Respectively:
- "Test that invokes multiple threads interacting in an unsafe or unanticipated manner. Flakiness is caused by, for example, race conditions resulting from implicit assumptions about the ordering of execution, leading to deadlocks in certain test runs."
- "Test makes an asynchronous call and does not explicitly wait for it to finish before evaluating assertions, typically using a fixed time delay instead. Results may be inconsistent in executions where the asynchronous call takes longer than the specified time to finish, leading to the flakiness."

We will focus on those two statements in the next part.

### TUnit's approach of parallelisation

Let's start by the second statement, as it is the easiest one to solve. Using `Task`, `async` and `await` - which are **idiomatic C#** - that scenario is simply not possible. Under the hood, the language deals with *"a pool of worker threads that are managed by the system" [17]*. The language itself can be trusted here. Of course the developer would have to use those, but it would low-key be freaky not to.

Let's focus on the first statement, which boils down to shared state (shared as in used by multiple tests that run in parallel).

#### Opt-in sharing

TUnit injects a fresh instance in each field for each test. If you want to share an instance, you would use `[ClassDataSource<T>]`.
Using this, you tell TUnit that you introduce shared state and personally manage it *[18]*.

#### Order and Dependence

You can annotate tests with `[Order]` and `[DependsOn]` to control the order of tests and limit the overlap. The latter is especially powerful because it keeps the parallelism but only makes sure certain tests do not overlap *[19]*.

#### Disable Parallelisation

You can mark certain tests as `[NotInParallel]`. You can also use a constraint key (something like `[NotInParallel("unique_key")]`) to say that certain tests of a group cannot run in parallel, but only restrict those *[20]*.

For example, you have a couple of tests that cannot run at the same time as one another, but they can still run alongside other tests. This is the perfect scenario for the keyed `[NotInParallel]` keyword.


## Bibliography

[1] Microsoft Learn, ‘Managed execution process’. [Online]. Available: https://learn.microsoft.com/en-us/dotnet/standard/managed-execution-process

[2] Microsoft Learn, ‘Native AOT deployment’. [Online]. Available: https://learn.microsoft.com/en-us/dotnet/core/deploying/native-aot/

[3] Microsoft Learn, ‘stackalloc expression’. [Online]. Available: https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/operators/stackalloc

[4] P. Carter, ‘Introducing C# Source Generators’. [Online]. Available: https://devblogs.microsoft.com/dotnet/introducing-c-source-generators/

[5] Microsoft Learn, ‘Asynchronous programming scenarios’. [Online]. Available: https://learn.microsoft.com/en-us/dotnet/csharp/asynchronous-programming/async-scenarios

[6] Microsoft Learn, ‘Test platforms overview for .NET’. [Online]. Available: https://learn.microsoft.com/en-us/dotnet/core/testing/test-platforms-overview

[7] Microsoft Learn, ‘Microsoft.Testing.Platform (MTP) overview’. [Online]. Available: https://learn.microsoft.com/en-us/dotnet/core/testing/microsoft-testing-platform-intro

[8] T. Longhurst, ‘TUnit’s Philosophy’. [Online]. Available: https://tunit.dev/docs/guides/philosophy

[9] Microsoft Learn, .‘NET dependency injection’. [Online]. Available: https://learn.microsoft.com/en-us/dotnet/core/extensions/dependency-injection/overview

[10] Microsoft Learn, T. Deschryver, and R. Anderson, ‘Tutorial: Create a controller-based web API with ASP.NET Core’. [Online]. Available: https://learn.microsoft.com/en-us/aspnet/core/tutorials/first-web-api?view=aspnetcore-10.0&tabs=visual-studio

[11] A. Adewole, C# and .NET Core Test-Driven Development, 1st edn. Packt Publishing, 2018.

[12] Microsoft Learn, ‘Integration tests in ASP.NET Core’. [Online]. Available: https://learn.microsoft.com/en-us/aspnet/core/test/integration-tests?view=aspnetcore-11.0&pivots=xunit

[13] T. Longhurst, ‘TUnit’s Things to know’. [Online]. Available: https://tunit.dev/docs/writing-tests/things-to-know

[14] T. Longhurst, ‘TUnit’s ASP.NET Core Integration Testing’. [Online]. Available: https://tunit.dev/docs/examples/aspnet/

[15] T. Longhurst, ‘TUnit’s Performance Benchmarks’. [Online]. Available: https://tunit.dev/docs/benchmarks

[16] O. Parry, G. Kapfhammer, M. Hilton, and P. McMinn, ‘A Survey of Flaky Tests’, Oct. 2021, doi: 10.1145/3476105.

[17] Microsoft Learn, ‘The managed thread pool’. [Online]. Available: https://learn.microsoft.com/en-us/dotnet/standard/threading/the-managed-thread-pool

[18] T. Longhurst, ‘TUnit’s Choosing a Data Approach’. [Online]. Available: https://tunit.dev/docs/writing-tests/data-driven-overview

[19] T. Longhurst, ‘TUnit’s Test Ordering & Dependencies’. [Online]. Available: https://tunit.dev/docs/writing-tests/ordering

[20] T. Longhurst, ‘TUnit’s Controlling Parallelism’. [Online]. Available: https://tunit.dev/docs/execution/parallelism
