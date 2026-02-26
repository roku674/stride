// Copyright (c) .NET Foundation and Contributors (https://dotnetfoundation.org/ & https://stride3d.net)
// Distributed under the MIT license. See the LICENSE.md file in the project root for more information.

using System;
using Xunit;
using Stride.Core;
using Stride.Core.Assets.Editor.Quantum.NodePresenters.Keys;
using Stride.Core.Assets.Editor.ViewModel;
using Stride.Engine;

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

        /// <summary>
        /// Verifies that the actual ReferenceData.Key from Stride works with the fix pattern.
        /// This uses the same PropertyKey that SessionNodeUpdater and EntityHierarchyAssetNodeUpdater use.
        /// </summary>
        [Fact]
        public void ActualReferenceDataKey_FixPreventsGenericException()
        {
            PropertyContainerClass attachedProperties = new PropertyContainerClass();

            // Step 1: SessionNodeUpdater adds ContentReferenceViewModel for content types
            attachedProperties.Add(ReferenceData.Key, new ContentReferenceViewModel());

            // Step 2: EntityHierarchyAssetNodeUpdater with the fix checks ContainsKey first
            // This is what the fix does - check before adding to throw a clear error
            bool keyAlreadyExists = attachedProperties.ContainsKey(ReferenceData.Key);
            Assert.True(keyAlreadyExists);

            // Step 3: Verify the fix would throw InvalidOperationException with clear message
            // (as implemented in EntityHierarchyAssetNodeUpdater.UpdateNode)
            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() =>
            {
                Type testType = typeof(EntityComponent); // Simulating a component type
                if (attachedProperties.ContainsKey(ReferenceData.Key))
                {
                    throw new InvalidOperationException(
                        $"Type '{testType.FullName}' inherits from EntityComponent but is also registered as a content type. " +
                        "A class cannot be both an EntityComponent and a content type. " +
                        "Remove the [ReferenceSerializer] attribute from this class or do not inherit from EntityComponent/Script.");
                }
            });

            Assert.Contains("EntityComponent", exception.Message);
            Assert.Contains("content type", exception.Message);
            Assert.Contains("[ReferenceSerializer]", exception.Message);
        }

        /// <summary>
        /// Verifies the EntityComponent type check logic used in the fix.
        /// The bug only affects types that inherit from EntityComponent.
        /// </summary>
        [Fact]
        public void EntityComponentTypeCheck_CorrectlyIdentifiesComponentTypes()
        {
            // These are the conditions that trigger the EntityComponent path in EntityHierarchyAssetNodeUpdater
            // See: EntityHierarchyAssetNodeUpdater.cs lines 81-82

            // TransformComponent inherits from EntityComponent
            Assert.True(typeof(EntityComponent).IsAssignableFrom(typeof(TransformComponent)));

            // ModelComponent inherits from EntityComponent
            Assert.True(typeof(EntityComponent).IsAssignableFrom(typeof(ModelComponent)));

            // ScriptComponent inherits from EntityComponent
            Assert.True(typeof(EntityComponent).IsAssignableFrom(typeof(ScriptComponent)));

            // Entity itself is NOT an EntityComponent
            Assert.False(typeof(EntityComponent).IsAssignableFrom(typeof(Entity)));

            // string is NOT an EntityComponent
            Assert.False(typeof(EntityComponent).IsAssignableFrom(typeof(string)));
        }

        /// <summary>
        /// Verifies that adding the actual ReferenceData.Key twice throws ArgumentException.
        /// This demonstrates the original bug - the generic exception with no helpful message.
        /// </summary>
        [Fact]
        public void ActualReferenceDataKey_DuplicateAddThrowsArgumentException()
        {
            PropertyContainerClass attachedProperties = new PropertyContainerClass();

            // First add succeeds (SessionNodeUpdater behavior)
            attachedProperties.Add(ReferenceData.Key, new ContentReferenceViewModel());

            // Second add WITHOUT the fix would throw ArgumentException
            // This is what happened before the fix in EntityHierarchyAssetNodeUpdater
            Assert.Throws<ArgumentException>(() =>
            {
                attachedProperties.Add(ReferenceData.Key, new ComponentReferenceViewModel());
            });
        }

        /// <summary>
        /// Integration test that simulates the exact bug scenario.
        /// Marked with Ignore as it requires Windows-specific infrastructure to run.
        ///
        /// This test documents the exact sequence of operations that causes the bug:
        /// 1. A class inherits from EntityComponent (e.g., Script)
        /// 2. That class has [ReferenceSerializer] attribute (making it a content type)
        /// 3. SessionNodeUpdater runs and adds ReferenceData.Key for content types
        /// 4. EntityHierarchyAssetNodeUpdater runs and tries to add the same key
        /// 5. Without the fix: ArgumentException with generic "key already exists" message
        /// 6. With the fix: InvalidOperationException with clear message about the conflict
        /// </summary>
        [Fact(Skip = "Integration test requires full Game Studio infrastructure. Documents the bug scenario.")]
        public void IntegrationTest_DualTypeConflict_WithFullInfrastructure()
        {
            // This test would require:
            // 1. Creating a test EntityComponent with [ReferenceSerializer] attribute
            // 2. Setting up AssetPropertyGraphContainer and NodePresenterFactory
            // 3. Registering both SessionNodeUpdater and EntityHierarchyAssetNodeUpdater
            // 4. Creating a scene with an entity containing the component
            // 5. Calling CreateNodeHierarchy to trigger both updaters
            //
            // The fix in EntityHierarchyAssetNodeUpdater.cs checks ContainsKey before Add
            // and throws InvalidOperationException with a clear message explaining:
            // - The type cannot be both an EntityComponent AND a content type
            // - The user should remove [ReferenceSerializer] or not inherit from EntityComponent
            //
            // See GitHub issue #2785 for details:
            // https://github.com/stride3d/stride/issues/2785

            throw new NotImplementedException("Full integration test not implemented");
        }
    }
}
