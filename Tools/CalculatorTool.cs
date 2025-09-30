using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using System.Data;

namespace AgenticAI.Ollama.Tools;

public class CalculatorTool : IAgentTool
{
    private readonly ILogger<CalculatorTool> _logger;

    public CalculatorTool(ILogger<CalculatorTool> logger)
    {
        _logger = logger;
    }

    public string Name => "calculator";

    public string Description =>
        "Perform mathematical calculations and expressions. " +
        "Parameters: 'expression' (string) - mathematical expression like '2+2', '10*5', 'sqrt(16)', etc.";

    public Task<string> ExecuteAsync(Dictionary<string, object> parameters, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Calculator tool called with parameters: {Parameters}",
            string.Join(", ", parameters.Select(p => $"{p.Key}={p.Value}")));

        if (!parameters.TryGetValue("expression", out var expressionObj))
        {
            return Task.FromResult(ToolResult.Error("Missing required parameter 'expression'").Content);
        }

        var expression = expressionObj.ToString()?.Trim();
        if (string.IsNullOrWhiteSpace(expression))
        {
            return Task.FromResult(ToolResult.Error("Expression cannot be empty").Content);
        }

        try
        {
            // Clean and validate the expression
            var cleanExpression = CleanExpression(expression);
            _logger.LogDebug("Evaluating expression: {Expression}", cleanExpression);

            var result = EvaluateExpression(cleanExpression);
            var response = $"The result of '{expression}' is: {result}";

            _logger.LogInformation("Calculator result: {Result}", result);
            return Task.FromResult(ToolResult.Success(response).Content);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error evaluating expression: {Expression}", expression);
            return Task.FromResult(ToolResult.Error($"Cannot evaluate expression '{expression}': {ex.Message}").Content);
        }
    }

    private string CleanExpression(string expression)
    {
        // Replace common mathematical functions and operators
        expression = expression.ToLower()
            .Replace("sqrt(", "Math.Sqrt(")
            .Replace("pow(", "Math.Pow(")
            .Replace("sin(", "Math.Sin(")
            .Replace("cos(", "Math.Cos(")
            .Replace("tan(", "Math.Tan(")
            .Replace("log(", "Math.Log(")
            .Replace("abs(", "Math.Abs(")
            .Replace("pi", "Math.PI")
            .Replace("e", "Math.E");

        return expression;
    }

    private double EvaluateExpression(string expression)
    {
        // For simple expressions, use DataTable.Compute
        // For more complex expressions with Math functions, we'd need a proper expression parser
        try
        {
            // Try simple evaluation first
            var dataTable = new DataTable();
            var result = dataTable.Compute(expression, null);
            return Convert.ToDouble(result);
        }
        catch
        {
            // If DataTable fails, try to handle Math functions
            // This is a simplified approach - in production, use a proper math parser like NCalc
            throw new InvalidOperationException($"Cannot evaluate complex expression: {expression}. Try simpler math like '2+2', '10*5', etc.");
        }
    }
}