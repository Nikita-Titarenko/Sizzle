package com.sizzle.app.push

import com.google.firebase.messaging.FirebaseMessagingService
import com.google.firebase.messaging.RemoteMessage
import com.sizzle.app.SizzleApp
import com.sizzle.app.data.TicketEvent

/** Receives push messages from the API (see RecipeNotificationSender and TicketNotificationSender on the server). */
class SizzleMessagingService : FirebaseMessagingService() {

    override fun onNewToken(token: String) {
        (application as SizzleApp).container.push.onNewToken(token)
    }

    override fun onMessageReceived(message: RemoteMessage) {
        val data = message.data
        val container = (application as SizzleApp).container
        // Data messages carry no text, so the notification is written in the app's language.
        if (container.session.session.value == null) return
        when (data["type"]) {
            RECIPE_CREATED -> Notifications.showNewRecipe(
                context = this,
                recipeId = data["recipeId"] ?: return,
                recipeName = data["recipeName"].orEmpty(),
                authorName = data["authorName"].orEmpty(),
            )
            TICKET_CREATED, TICKET_MESSAGE, TICKET_CLOSED -> onTicketPush(data)
        }
    }

    private fun onTicketPush(data: Map<String, String>) {
        val container = (application as SizzleApp).container
        val ticketId = data["ticketId"] ?: return
        val type = data["type"]
        container.ticketEvents.emit(
            when (type) {
                TICKET_CREATED -> TicketEvent.Created(ticketId)
                TICKET_CLOSED -> TicketEvent.Closed(ticketId)
                else -> TicketEvent.Message(ticketId)
            },
        )
        // The chat is on screen and refreshes itself.
        if (container.ticketEvents.openTicketId == ticketId) return
        Notifications.showTicket(
            context = this,
            ticketId = ticketId,
            kind = when {
                type == TICKET_CREATED -> Notifications.TicketKind.Created
                type == TICKET_CLOSED -> Notifications.TicketKind.Closed
                data["isAdminMessage"] == "true" -> Notifications.TicketKind.Reply
                else -> Notifications.TicketKind.UserMessage
            },
            subject = data["subject"].orEmpty(),
            senderName = data["senderName"].orEmpty(),
            text = data["text"].orEmpty(),
        )
    }

    private companion object {
        const val RECIPE_CREATED = "recipe_created"
        const val TICKET_CREATED = "ticket_created"
        const val TICKET_MESSAGE = "ticket_message"
        const val TICKET_CLOSED = "ticket_closed"
    }
}
