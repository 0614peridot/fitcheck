using System;
using FitCheck.Data;

namespace FitCheck.Core
{
    [Serializable]
    public sealed class FitSessionState
    {
        public ProductDefinition CurrentProduct;
        public string CurrentSelectedSize;
        public string RecommendedSize;
        public string FitMessage;
        public bool AddToCartSucceeded;
        public string LastScreenState;

        public void ResetCartResult()
        {
            AddToCartSucceeded = false;
        }
    }
}
