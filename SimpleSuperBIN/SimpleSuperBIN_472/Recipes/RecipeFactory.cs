using System;
using System.Collections.Generic;
using System.IO;
using System.Xaml;
using System.Xml;
using Win_SuperBBase_DLL.DeviceTask;

namespace SimpleSuperbIN_472.Recipes
{
    public partial class RecipeFactory
    {
        public RecipeDefinition LoadFromXaml(string filePath)
        {
            using (var fs = File.OpenRead(filePath))
            {
                var settings = new XamlXmlReaderSettings();
                settings.LocalAssembly = typeof(RecipeDefinition).Assembly;

                using (var reader = new XamlXmlReader(fs, settings))
                {
                    object obj = XamlServices.Load(reader);
                    var recipe = obj as RecipeDefinition;
                    if (recipe == null)
                        throw new InvalidDataException("Invalid recipe root. Expect RecipeDefinition.");
                    return recipe;
                }
            }
        }

        public RecipeDefinition LoadFromXamlText(string xamlText)
        {
            if (string.IsNullOrWhiteSpace(xamlText))
                throw new ArgumentException("XAML text is empty.", nameof(xamlText));

            var settings = new XamlXmlReaderSettings
            {
                LocalAssembly = typeof(RecipeDefinition).Assembly
            };

            using (var sr = new StringReader(xamlText))
            using (var xr = XmlReader.Create(sr, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit }))
            using (var reader = new XamlXmlReader(xr, settings))
            {
                var obj = XamlServices.Load(reader);
                var recipe = obj as RecipeDefinition;
                if (recipe == null)
                    throw new InvalidDataException("Invalid recipe root. Expect RecipeDefinition.");
                return recipe;
            }
        }

        public IList<string> Validate(RecipeDefinition recipe, RecipeRuntimeContext ctx)
        {
            var errors = new List<string>();
            if (recipe == null) { errors.Add("Recipe is null."); return errors; }
            if (string.IsNullOrWhiteSpace(recipe.Name)) errors.Add("Recipe.Name is required.");
            if (recipe.Steps == null || recipe.Steps.Count == 0) errors.Add("Recipe.Steps is empty.");

            // step-level validation
            foreach (var step in recipe.Steps)
            {
                if (step == null) { errors.Add("Null step found."); continue; }
                foreach (var e in step.Validate(ctx))
                    errors.Add(e);
            }
            return errors;
        }

        public IEnumerable<IDeviceTask> Compile(RecipeDefinition recipe, RecipeRuntimeContext ctx)
        {
            foreach (var step in recipe.Steps)
            {
                if (ctx != null && ctx.IsAbortRequested != null && ctx.IsAbortRequested())
                    yield break;

                foreach (var task in step.BuildTasks(ctx))
                    yield return task;
            }
        }

        public bool TryLoadFromXamlText(string xamlText,
                                       out RecipeDefinition recipe,
                                       out string error,
                                       out int lineNumber,
                                       out int linePosition)
        {
            recipe = null;
            error = null;
            lineNumber = 0;
            linePosition = 0;

            try
            {
                recipe = LoadFromXamlText(xamlText);
                return true;
            }
            catch (XamlParseException xpe)
            {
                error = xpe.Message;
                lineNumber = xpe.LineNumber;
                linePosition = xpe.LinePosition;
                return false;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }
    }
}