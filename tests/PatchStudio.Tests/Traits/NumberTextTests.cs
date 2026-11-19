// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using PatchStudio.Contract.Edits;
using PatchStudio.Resources;
using Shouldly;

namespace PatchStudio.Tests.Traits;

public sealed class NumberTextTests
{
    [Fact]
    public void ANumberIsReadAsTheUsersCultureWritesItAndTextThatIsNoneIsNotOne()
    {
        var culture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");

            NumberText.Read("1,5").ShouldBe(1.5);
            NumberText.Read(" -2e3 ").ShouldBe(-2000);
            NumberText.Read("1,5", RecordField.Weight).ShouldBe(1.5);
            NumberText.Read("heavy").ShouldBeNull();
            NumberText.Read("").ShouldBeNull();
            NumberText.Read(null).ShouldBeNull();
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            NumberText.Read("1.5").ShouldBe(1.5);
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
    }

    [Fact]
    public void TextForAFieldThatIsNoNumberIsRefusedNamingTheField() =>
        Should.Throw<FormatException>(() => NumberText.Read("heavy", RecordField.Weight))
            .Message.ShouldBe(Formats.Format(Formats.EditInvalidNumber, Strings.EditWeight));
}
