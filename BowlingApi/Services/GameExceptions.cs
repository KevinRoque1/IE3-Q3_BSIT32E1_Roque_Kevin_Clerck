namespace BowlingApi.Services;

// The service throws these; the controller turns them into 400 / 404 / 409.
public class BadRequestException : Exception { public BadRequestException(string message) : base(message) { } }
public class NotFoundException : Exception { public NotFoundException(string message) : base(message) { } }
public class ConflictException : Exception { public ConflictException(string message) : base(message) { } }