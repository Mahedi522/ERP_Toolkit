using FluentValidation;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace ERP_Toolkit.Application.Common.Behaviors;

// This is a MediatR Pipeline Behavior.
// Think of it like middleware — it runs BETWEEN the controller sending a command
// and the handler processing it.
// Flow: Controller → [ValidationBehavior runs here] → Handler
// If validation fails, an exception is thrown and the handler never runs.
// This means handlers can trust that incoming data is already valid.

public class ValidationBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse> where TRequest : IRequest<TResponse>
{
    private readonly IEnumerable<IValidator<TRequest>> _validators;

    public ValidationBehavior(IEnumerable<IValidator<TRequest>> validators) => _validators = validators;

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        if (!_validators.Any()) 
            return await next(); // No validators? Move on.

        var context = new ValidationContext<TRequest>(request);

        // Run ALL validators and collect failures.
        var failures = _validators
            .Select(v => v.Validate(context))
            .SelectMany(r => r.Errors)
            .Where(f => f != null)
            .ToList();

        if (failures.Any())
            throw new ValidationException(failures); // Caught by global error handler.

        return await next(); // All good — proceed to the handler.
    }
}