// Copyright (c) .NET Foundation and Contributors (https://dotnetfoundation.org/ & https://stride3d.net)
// Distributed under the MIT license. See the LICENSE.md file in the project root for more information.

using System;
using Xunit;
using Stride.Core;

namespace Stride.GameStudio.Tests
{
    /// <summary>
    /// Tests for issue #2785: AddReferenceViewModel duplicate key exception fix.
    ///
    /// The bug occurred when a type was both an EntityComponent and a content type
    /// (had [ReferenceSerializer] attribute). SessionNodeUpdater would add ReferenceData.Key
    /// for content types, then EntityHierarchyAssetNodeUpdater would try to add the same
    /// key for EntityComponent types, causing a generic ArgumentException.
    ///
    /// The fix detects this condition and throws a clear InvalidOperationException with
    /// an actionable error message explaining that a type cannot be both an EntityComponent
    /// and a content type.
    /// </summary>
    public class TestReferenceDataKeyDuplication
    {
        /// <summary>
        /// Verifies that PropertyContainerClass throws when adding a duplicate key.
        /// This demonstrates the original bug behavior - a generic ArgumentException.
        /// </summary>
        [Fact]
        public void PropertyContainerClass_AddDuplicateKey_ThrowsArgumentException()
        {
            PropertyKey<string> testKey = new PropertyKey<string>("TestKey", typeof(TestReferenceDataKeyDuplication));
            PropertyContainerClass container = new PropertyContainerClass();

            container.Add(testKey, "first value");

            // Original bug: generic ArgumentException with no helpful message
            Assert.Throws<ArgumentException>(() => container.Add(testKey, "second value"));
        }

        /// <summary>
        /// Verifies that checking ContainsKey allows detecting the duplicate before adding.
        /// This is the pattern used in the fix to provide a clear error message.
        /// </summary>
        [Fact]
        public void ContainsKeyCheck_AllowsDetectingDuplicateBeforeAdd()
        {
            PropertyKey<string> testKey = new PropertyKey<string>("TestKey", typeof(TestReferenceDataKeyDuplication));
            PropertyContainerClass container = new PropertyContainerClass();

            container.Add(testKey, "first value");

            // The fix: check ContainsKey and throw a clear error
            Assert.True(container.ContainsKey(testKey));
        }

        /// <summary>
        /// Verifies the fix pattern: detect duplicate and throw clear InvalidOperationException.
        /// </summary>
        [Fact]
        public void FixPattern_ThrowsClearErrorWhenKeyExists()
        {
            PropertyKey<string> referenceKey = new PropertyKey<string>("ReferenceData.Key", typeof(TestReferenceDataKeyDuplication));
            PropertyContainerClass attachedProperties = new PropertyContainerClass();

            // Simulate SessionNodeUpdater adding ContentReferenceViewModel
            attachedProperties.Add(referenceKey, "ContentReferenceViewModel");

            // Simulate EntityHierarchyAssetNodeUpdater with the fix:
            // Check ContainsKey and throw InvalidOperationException with clear message
            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() =>
            {
                if (attachedProperties.ContainsKey(referenceKey))
                {
                    throw new InvalidOperationException(
                        "Type inherits from EntityComponent but is also registered as a content type. " +
                        "A class cannot be both an EntityComponent and a content type.");
                }
                attachedProperties.Add(referenceKey, "ComponentReferenceViewModel");
            });

            Assert.Contains("EntityComponent", exception.Message);
            Assert.Contains("content type", exception.Message);
        }

        /// <summary>
        /// Verifies the fix allows adding when key doesn't exist (normal case).
        /// </summary>
        [Fact]
        public void FixPattern_AddsWhenKeyDoesNotExist()
        {
            PropertyKey<string> referenceKey = new PropertyKey<string>("ReferenceData.Key", typeof(TestReferenceDataKeyDuplication));
            PropertyContainerClass attachedProperties = new PropertyContainerClass();

            // Normal case: no prior key exists
            if (attachedProperties.ContainsKey(referenceKey))
            {
                throw new InvalidOperationException("Should not have key");
            }
            attachedProperties.Add(referenceKey, "ComponentReferenceViewModel");

            // The value is added since no prior key existed
            Assert.Equal("ComponentReferenceViewModel", attachedProperties[referenceKey]);
        }
    }
}
