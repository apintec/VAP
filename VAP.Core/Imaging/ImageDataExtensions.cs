using System.Collections.Generic;
using VAP.Core.Models;

namespace VAP.Core.Imaging
{
    /// <summary>
    /// ImageData extension methods
    /// </summary>
    public static class ImageDataExtensions
    {
        public static AlgorithmContext ToAlgorithmContext(this ImageData image, Dictionary<string, object> parameters = null)
        {
            return new AlgorithmContext
            {
                Image = image,
                Parameters = parameters ?? new Dictionary<string, object>()
            };
        }
    }
}
