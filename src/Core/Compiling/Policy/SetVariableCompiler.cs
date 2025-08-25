// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

using System.Xml.Linq;

using Microsoft.Azure.ApiManagement.PolicyToolkit.Authoring;
using Microsoft.Azure.ApiManagement.PolicyToolkit.Compiling.Diagnostics;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Microsoft.Azure.ApiManagement.PolicyToolkit.Compiling.Policy;

public class SetVariableCompiler : IMethodPolicyHandler
{
    public string MethodName => nameof(IInboundContext.SetVariable);

    public void Handle(IDocumentCompilationContext context, InvocationExpressionSyntax node)
    {
        var arguments = node.ArgumentList.Arguments;
        if (arguments.Count is < 2 or > 3)
        {
            context.Report(Diagnostic.Create(
                CompilationErrors.ArgumentCountMissMatchForPolicy,
                node.ArgumentList.GetLocation(),
                "set-variable"));
            return;
        }

        var name = node.ArgumentList.Arguments[0].Expression.ProcessParameter(context);
        var value = node.ArgumentList.Arguments[1].Expression.ProcessParameter(context);
        var setVariable = new XElement("set-variable",
            new XAttribute("name", name),
            new XAttribute("value", value));
        if (node.ArgumentList.Arguments.Count == 3)
        {
            var policyId = node.ArgumentList.Arguments[2].Expression.ProcessParameter(context);
            if (!string.IsNullOrEmpty(policyId))
            {
                setVariable.Add(new XAttribute("id", policyId));
            }
        }
        context.AddPolicy(setVariable);
    }
}