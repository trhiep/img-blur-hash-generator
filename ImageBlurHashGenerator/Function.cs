using Amazon.Lambda.APIGatewayEvents;
using Amazon.Lambda.Core;
using Blurhash.ImageSharp;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using System.Text.Json;

// Assembly attribute to enable the Lambda function's JSON input to be converted into a .NET class.
[assembly: LambdaSerializer(typeof(Amazon.Lambda.Serialization.SystemTextJson.DefaultLambdaJsonSerializer))]

namespace ImageBlurHashGenerator;

public class Function
{

    /// <summary>
    /// A simple function that take an image in base64 format and return a blurhash string.
    /// </summary>
    /// <param name="request">The event for the Lambda function handler to process.</param>
    /// <param name="context">The ILambdaContext that provides methods for logging and describing the Lambda environment.</param>
    /// <returns></returns>
    public APIGatewayProxyResponse FunctionHandler(APIGatewayProxyRequest request, ILambdaContext context)
    {
        context.Logger.LogInformation("Received request to generate blur hash for an image.");

        try
        {
            byte[] imageBytes;

            // 1. Check if the API Gateway is encoding the binary payload in base64 internally
            if (request.IsBase64Encoded && !string.IsNullOrEmpty(request.Body))
            {
                imageBytes = Convert.FromBase64String(request.Body);
            }
            else if (!string.IsNullOrEmpty(request.Body))
            {
                // Convert the raw text to bytes (assuming it's a base64 string)
                imageBytes = System.Text.Encoding.UTF8.GetBytes(request.Body);
            }
            else
            {
                return CreateResponse(400, new { error = "Cannot find the image data." });
            }

            // 2. Load the image directly from the byte array
            using (var ms = new MemoryStream(imageBytes))
            using (Image<Rgb24> image = Image.Load<Rgb24>(ms))
            {
                // Resize the image to a smaller size for blurhash generation
                int targetWidth = 32;
                int targetHeight = (int)((double)image.Height / image.Width * targetWidth);
                if (targetHeight <= 0) targetHeight = 32;

                image.Mutate(x => x.Resize(targetWidth, targetHeight));

                var blurhashEncoder = new Encoder();
                string blurHash = blurhashEncoder.Encode(image, 7, 5);

                context.Logger.LogInformation($"Blur hash generated: {blurHash}");

                return CreateResponse(200, new { BlurHash = blurHash });
            }
        }
        catch (Exception ex)
        {
            context.Logger.LogError($"Error when process file: {ex.Message}");
            return CreateResponse(500, new { error = "Cannot read the file format", details = ex.Message });
        }
    }

    private APIGatewayProxyResponse CreateResponse(int statusCode, object body)
    {
        return new APIGatewayProxyResponse
        {
            StatusCode = statusCode,
            Headers = new Dictionary<string, string> {
            { "Content-Type", "application/json" },
            { "Access-Control-Allow-Origin", "*" }
        },
            Body = JsonSerializer.Serialize(body)
        };
    }
}
