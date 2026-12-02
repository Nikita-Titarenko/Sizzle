package com.sizzle.app.data

import kotlinx.coroutines.flow.MutableSharedFlow
import kotlinx.coroutines.flow.SharedFlow

/** Something changed in a support ticket; arrives as a push from the API (see TicketNotificationSender). */
sealed interface TicketEvent {
    val ticketId: String

    data class Created(override val ticketId: String) : TicketEvent
    data class Message(override val ticketId: String) : TicketEvent
    data class Closed(override val ticketId: String) : TicketEvent
}

/** Lets open support screens refresh when a push arrives, and knows which chat is on screen. */
class TicketEvents {
    private val _events = MutableSharedFlow<TicketEvent>(extraBufferCapacity = 16)
    val events: SharedFlow<TicketEvent> = _events

    /** The ticket whose chat is visible; its messages need no system notification. */
    @Volatile
    var openTicketId: String? = null

    fun emit(event: TicketEvent) {
        _events.tryEmit(event)
    }
}
