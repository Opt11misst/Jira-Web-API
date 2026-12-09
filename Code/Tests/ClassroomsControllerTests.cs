using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Xunit;
using Api.Controllers;
using Api.Models;

namespace Tests;

public class ClassroomsControllerTests
{
    [Fact]
    public async Task CreateClassroom_ReturnsCreatedResult_WhenDataIsValid()
    {
        // Arrange - ініціалізуємо контролер та тестову аудиторію
        var controller = new ClassroomsController(TestDb.Create());
        var newClassroom = new Classroom { Number = "404a", Capacity = 50, HasProjector = true };

        // Act - викликаємо асинхронний метод Post
        var result = await controller.Post(newClassroom);

        // Assert - перевіряємо статус 201 Created та правильність даних
        var createdResult = Assert.IsType<CreatedAtActionResult>(result);
        var returnedClassroom = Assert.IsType<Classroom>(createdResult.Value);
        Assert.Equal("404a", returnedClassroom.Number);
    }
    [Fact]
    public async Task Get_ByCapacity_ReturnsFilteredClassrooms()
    {
        // Arrange - створюємо контролер і додаємо дві різні аудиторії
        var controller = new ClassroomsController(TestDb.Create());
        await controller.Post(new Classroom { Number = "101", Capacity = 30, HasProjector = false });
        await controller.Post(new Classroom { Number = "102", Capacity = 50, HasProjector = true });

        // Act - намагаємося отримати аудиторії з місткістю від 40 місць
        // (Visual Studio підкреслить цей рядок червоним, бо методу Get з таким параметром ще немає)
        var result = await controller.Get(minCapacity: 40);

        // Assert - перевіряємо, що повернувся статус 200 OK і правильний список
        var okResult = Assert.IsType<OkObjectResult>(result);
        var classrooms = Assert.IsAssignableFrom<System.Collections.Generic.IEnumerable<Classroom>>(okResult.Value);

        // Переконуємося, що велика аудиторія є в списку, а малої - немає
        Assert.Contains(classrooms, c => c.Number == "102");
        Assert.DoesNotContain(classrooms, c => c.Number == "101");
    }

    [Fact]
    public async Task Get_WhenNoClassroomsMatch_ReturnsNotFoundWithMessage()
    {
        using var db = TestDb.Create();
        db.Classrooms.Add(new Classroom { Number = "101", Capacity = 30, HasProjector = false });
        await db.SaveChangesAsync();
        var controller = new ClassroomsController(db);

        var result = await controller.Get(minCapacity: 40);

        var notFoundResult = Assert.IsType<NotFoundObjectResult>(result);
        Assert.Equal("Аудиторій за заданими параметрами не знайдено.", notFoundResult.Value);
    }

    [Fact]
    public async Task Get_WhenNoClassroomsExist_ReturnsNotFoundWithMessage()
    {
        using var db = TestDb.Create();
        var controller = new ClassroomsController(db);

        var result = await controller.Get();

        var notFoundResult = Assert.IsType<NotFoundObjectResult>(result);
        Assert.Equal("Аудиторій за заданими параметрами не знайдено.", notFoundResult.Value);
    }

    [Fact]
    public async Task Get_WhenCombinedFiltersMatchNoClassrooms_ReturnsNotFoundWithMessage()
    {
        using var db = TestDb.Create();
        db.Classrooms.Add(new Classroom { Number = "101", Capacity = 50, HasProjector = false });
        await db.SaveChangesAsync();
        var controller = new ClassroomsController(db);

        var result = await controller.Get(minCapacity: 40, hasProjector: true);

        var notFoundResult = Assert.IsType<NotFoundObjectResult>(result);
        Assert.Equal("Аудиторій за заданими параметрами не знайдено.", notFoundResult.Value);
    }

    [Fact]
    public async Task Get_WithoutHasProjector_ReturnsAllClassrooms()
    {
        using var db = TestDb.Create();
        db.Classrooms.AddRange(
            new Classroom { Number = "101", Capacity = 30, HasProjector = false },
            new Classroom { Number = "102", Capacity = 50, HasProjector = true });
        await db.SaveChangesAsync();
        var controller = new ClassroomsController(db);

        var result = await controller.Get();

        var classrooms = Assert.IsAssignableFrom<IEnumerable<Classroom>>(
            Assert.IsType<OkObjectResult>(result).Value);
        Assert.Equal(2, classrooms.Count());
    }

    [Fact]
    public async Task Get_ByHasProjectorTrue_ReturnsOnlyClassroomsWithProjector()
    {
        using var db = TestDb.Create();
        db.Classrooms.AddRange(
            new Classroom { Number = "101", Capacity = 30, HasProjector = false },
            new Classroom { Number = "102", Capacity = 50, HasProjector = true });
        await db.SaveChangesAsync();
        var controller = new ClassroomsController(db);

        var result = await controller.Get(hasProjector: true);

        var classrooms = Assert.IsAssignableFrom<IEnumerable<Classroom>>(
            Assert.IsType<OkObjectResult>(result).Value);
        Assert.Equal(new[] { "102" }, classrooms.Select(c => c.Number));
    }

    [Fact]
    public async Task Get_ByHasProjectorFalse_ReturnsOnlyClassroomsWithoutProjector()
    {
        using var db = TestDb.Create();
        db.Classrooms.AddRange(
            new Classroom { Number = "101", Capacity = 30, HasProjector = false },
            new Classroom { Number = "102", Capacity = 50, HasProjector = true });
        await db.SaveChangesAsync();
        var controller = new ClassroomsController(db);

        var result = await controller.Get(hasProjector: false);

        var classrooms = Assert.IsAssignableFrom<IEnumerable<Classroom>>(
            Assert.IsType<OkObjectResult>(result).Value);
        Assert.Equal(new[] { "101" }, classrooms.Select(c => c.Number));
    }

    [Fact]
    public async Task Get_ByHasProjectorAndMinCapacity_AppliesBothFilters()
    {
        using var db = TestDb.Create();
        db.Classrooms.AddRange(
            new Classroom { Number = "101", Capacity = 30, HasProjector = true },
            new Classroom { Number = "102", Capacity = 50, HasProjector = true },
            new Classroom { Number = "103", Capacity = 60, HasProjector = false });
        await db.SaveChangesAsync();
        var controller = new ClassroomsController(db);

        var result = await controller.Get(minCapacity: 40, hasProjector: true);

        var classrooms = Assert.IsAssignableFrom<IEnumerable<Classroom>>(
            Assert.IsType<OkObjectResult>(result).Value);
        Assert.Equal(new[] { "102" }, classrooms.Select(c => c.Number));
    }

    [Fact]
    public async Task CreateBooking_ReturnsConflict_WhenTimeOverlaps()
    {
        // Arrange
        var controller = new BookingsController(TestDb.Create());
        var baseTime = DateTime.Now;

        // 1. Успішно бронюємо аудиторію "102" на 2 години
        await controller.Post(new Booking
        {
            ClassroomId = "102",
            StartTime = baseTime,
            EndTime = baseTime.AddHours(2)
        });

        // 2. Створюємо конфліктне бронювання (починається через 1 годину, тобто перетинається)
        var overlappingBooking = new Booking
        {
            ClassroomId = "102",
            StartTime = baseTime.AddHours(1),
            EndTime = baseTime.AddHours(3)
        };

        // Act - намагаємося зберегти конфліктне бронювання
        var result = await controller.Post(overlappingBooking);

        // Assert - очікуємо, що API відмовить і поверне статус 409 Conflict (або 400 Bad Request)
        Assert.IsType<ConflictObjectResult>(result);
    }

}
