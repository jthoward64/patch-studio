// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using Shouldly;

namespace PatchStudio.Core.Tests.Rules;

public sealed class RecordConditionTests
{
    [Fact]
    public void AConditionAddedByAChangeIsWrittenOutAsText()
    {
        var condition = new RecordCondition("GetIsSex", null, "EqualTo", 1);

        condition.ToString().ShouldBe("RecordCondition { Function = GetIsSex, Parameter = , Operator = EqualTo, Value = 1, Global = , Or = False, Source = , RunOn = , Reference =  }");
    }
}
