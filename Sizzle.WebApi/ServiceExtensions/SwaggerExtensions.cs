using Microsoft.OpenApi;

namespace Sizzle.WebApi.ServiceExtensions;

public static class SwaggerExtensions
{
    public static IServiceCollection AddSwaggerDocumentation(this IServiceCollection services)
    {
        services.AddOpenApi();
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "Sizzle API",
                Version = "v1",
                Description = """
                    ## Error responses

                    Handled errors return an array of errors (including validation errors):

                    ```json
                    [
                      {
                        "message": "Recipe not found",
                        "field": "",
                        "key": 0,
                        "parameters": {}
                      }
                    ]
                    ```

                    `key` is the numeric `ErrorKey` value; for example, `0` is `NotFound` and `6` is `BadRequest`.

                    ## Recipe notifications (SignalR)

                    Connect to `/hubs/recipes` using a JWT. The server sends the `RecipeCreated` event to users following the recipe author. The event payload is:

                    ```json
                    {
                      "recipeId": "00000000-0000-0000-0000-000000000000",
                      "recipeName": "Recipe name",
                      "authorId": "00000000-0000-0000-0000-000000000000",
                      "authorName": "Author name",
                      "createdAt": "2026-10-30T12:00:00Z"
                    }
                    ```

                    JavaScript client (install `@microsoft/signalr`):

                    ```js
                    import * as signalR from "@microsoft/signalr";

                    const connection = new signalR.HubConnectionBuilder()
                      .withUrl("https://localhost:7104/hubs/recipes", {
                        accessTokenFactory: () => jwtToken
                      })
                      .withAutomaticReconnect()
                      .build();

                    connection.on("RecipeCreated", notification => {
                      console.log(notification.recipeName, notification.authorName);
                    });

                    await connection.start();
                    ```

                    Replace the URL with your API origin and `jwtToken` with the signed-in user's JWT.

                    ## Ticket chat notifications (SignalR)

                    Connect to `/hubs/support-tickets` using a JWT. Join a ticket room and listen for new messages.
                    Admin connections are also added to an `admins` group: they receive every user message and new ticket
                    without joining a room. The ticket owner receives messages and closes for their tickets on any connection.
                    A client can receive the same message more than once (room + user/admins), so de-duplicate by `id`.

                    Server hub methods:

                    - `JoinTicket(ticketId: Guid)`
                    - `LeaveTicket(ticketId: Guid)`

                    The server sends `TicketMessageReceived` with payload:

                    ```json
                    {
                      "id": "00000000-0000-0000-0000-000000000000",
                      "ticketId": "00000000-0000-0000-0000-000000000000",
                      "senderId": "00000000-0000-0000-0000-000000000000",
                      "senderEmail": "user@example.com",
                      "senderName": "User",
                      "senderImageUrl": null,
                      "isAdminMessage": false,
                      "text": "Message text",
                      "createdAt": "2026-10-30T12:00:00Z"
                    }
                    ```

                    The server also sends:

                    - `TicketUpdated` (admins only) with a `SupportTicketListItemDto` when a ticket is created.
                    - `TicketClosed` with `{ "ticketId": "..." }` when an admin closes a ticket.

                    ## Ticket push notifications (FCM)

                    Data messages with `type`:

                    - `ticket_created` (to admins): `ticketId`, `subject`, `senderName`, `text`
                    - `ticket_message` (to admins for user messages, to the owner for admin replies): `ticketId`, `messageId`,
                      `subject`, `senderName`, `isAdminMessage` (`"true"`/`"false"`), `text` (preview, up to 180 characters)
                    - `ticket_closed` (to the owner): `ticketId`, `subject`

                    JavaScript client example:

                    ```js
                    import * as signalR from "@microsoft/signalr";

                    const connection = new signalR.HubConnectionBuilder()
                      .withUrl("https://localhost:7104/hubs/support-tickets", {
                        accessTokenFactory: () => jwtToken
                      })
                      .withAutomaticReconnect()
                      .build();

                    connection.on("TicketMessageReceived", message => {
                      console.log(message.ticketId, message.text);
                    });

                    await connection.start();
                    await connection.invoke("JoinTicket", ticketId);
                    ```
                    """
            });
            options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, "Sizzle.WebApi.xml"));
            options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT"
            });
            options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference("Bearer", document)] = []
            });
        });

        return services;
    }

    public static WebApplication UseSwaggerDocumentation(this WebApplication app)
    {
        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
            app.UseSwagger();
            app.UseSwaggerUI();
        }

        return app;
    }
}
