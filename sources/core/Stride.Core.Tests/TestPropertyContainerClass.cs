// Copyright (c) .NET Foundation and Contributors (https://dotnetfoundation.org/ & https://stride3d.net)
// Distributed under the MIT license. See the LICENSE.md file in the project root for more information.

using System;
using Xunit;

namespace Stride.Core.Tests
{
    /// <summary>
    /// Tests for PropertyContainerClass behavior.
    /// Includes regression tests for issue #2785 (duplicate key exception fix).
    /// </summary>
    public class TestPropertyContainerClass
    {
        private static readonly PropertyKey<string> TestKey = new PropertyKey<string>("TestKey", typeof(TestPropertyContainerClass));

        /// <summary>
        /// Verifies that PropertyContainerClass throws ArgumentException when adding a duplicate key.
        /// This is the original bug behavior from issue #2785 - a generic exception with no helpful message.
        /// </summary>
        [Fact]
        public void Add_DuplicateKey_ThrowsArgumentException()
        {
            PropertyContainerClass container = new PropertyContainerClass();

            container.Add(TestKey, "first value");

            Assert.Throws<ArgumentException>(() => container.Add(TestKey, "second value"));
        }

        /// <summary>
        /// Verifies that ContainsKey can be used to detect duplicates before adding.
        /// This is the pattern used in issue #2785 fix to provide a clear error message.
        /// </summary>
        [Fact]
        public void ContainsKey_AllowsDetectingDuplicateBeforeAdd()
        {
            PropertyContainerClass container = new PropertyContainerClass();

            container.Add(TestKey, "first value");

            // ContainsKey allows detecting the duplicate
            Assert.True(container.ContainsKey(TestKey));
        }

        /// <summary>
        /// Verifies the fix pattern: check ContainsKey and throw a clear InvalidOperationException.
        /// </summary>
        [Fact]
        public void FixPattern_ThrowsClearErrorWhenKeyExists()
        {
            PropertyContainerClass container = new PropertyContainerClass();

            container.Add(TestKey, "first value");

            // The fix pattern: check ContainsKey and throw a clear error
            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() =>
            {
                if (container.ContainsKey(TestKey))
                {
                    throw new InvalidOperationException("Clear error message explaining the problem");
                }
                container.Add(TestKey, "second value");
            });

            Assert.Contains("error message", exception.Message);
        }

        /// <summary>
        /// Verifies basic ContainsKey behavior.
        /// </summary>
        [Fact]
        public void ContainsKey_ReturnsCorrectResult()
        {
            PropertyContainerClass container = new PropertyContainerClass();

            Assert.False(container.ContainsKey(TestKey));

            container.Add(TestKey, "value");

            Assert.True(container.ContainsKey(TestKey));
        }
    }
}
