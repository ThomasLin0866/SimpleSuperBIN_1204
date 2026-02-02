using System;
using SimpleSuperbIN_472.FlowControl;

namespace SimpleSuperbIN_472.Recipes
{
    public sealed class RecipeManagerService
    {
        private readonly RecipeFactory _factory;
        private readonly TaskFlowControl _flow;

        public RecipeManagerService(RecipeFactory factory, TaskFlowControl flow)
        {
            _factory = factory;
            _flow = flow;
        }

        public RecipeDefinition Current { get; private set; }
        public string CurrentPath { get; private set; }

        public void Load(string xamlPath)
        {
            Current = _factory.LoadFromXaml(xamlPath);
            CurrentPath = xamlPath;
        }

        public void Enqueue(RecipeRuntimeContext ctx)
        {
            var errors = _factory.Validate(Current, ctx);
            if (errors.Count > 0)
                throw new InvalidOperationException(string.Join(Environment.NewLine, errors));

            foreach (var task in _factory.Compile(Current, ctx))
                _flow.AddTask(task);
        }
    }
}