namespace Milemeter.Application.Abstractions;

public class UniqueConstraintViolationException(Exception inner) : Exception("A unique constraint was violated.", inner);
