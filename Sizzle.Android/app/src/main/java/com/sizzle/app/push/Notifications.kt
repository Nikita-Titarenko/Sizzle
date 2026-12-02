package com.sizzle.app.push

import android.Manifest
import android.app.NotificationChannel
import android.app.NotificationManager
import android.app.PendingIntent
import android.content.Context
import android.content.Intent
import android.content.pm.PackageManager
import android.net.Uri
import android.os.Build
import androidx.core.app.NotificationCompat
import androidx.core.app.NotificationManagerCompat
import androidx.core.content.ContextCompat
import com.sizzle.app.MainActivity
import com.sizzle.app.R

/** System notifications: "New recipes" for followed cooks and "Support" for ticket conversations. */
object Notifications {

    enum class TicketKind { Created, UserMessage, Reply, Closed }

    fun createChannels(context: Context) {
        val recipes = NotificationChannel(
            context.getString(R.string.notification_channel_new_recipes_id),
            context.getString(R.string.notification_channel_new_recipes),
            NotificationManager.IMPORTANCE_HIGH,
        ).apply {
            description = context.getString(R.string.notification_channel_new_recipes_description)
        }
        val support = NotificationChannel(
            context.getString(R.string.notification_channel_support_id),
            context.getString(R.string.notification_channel_support),
            NotificationManager.IMPORTANCE_HIGH,
        ).apply {
            description = context.getString(R.string.notification_channel_support_description)
        }
        context.getSystemService(NotificationManager::class.java).createNotificationChannels(listOf(recipes, support))
    }

    fun canPost(context: Context): Boolean {
        val granted = Build.VERSION.SDK_INT < Build.VERSION_CODES.TIRAMISU ||
            ContextCompat.checkSelfPermission(context, Manifest.permission.POST_NOTIFICATIONS) == PackageManager.PERMISSION_GRANTED
        return granted && NotificationManagerCompat.from(context).areNotificationsEnabled()
    }

    /** Link that opens a recipe; MainActivity routes sizzle:// links to screens. */
    fun recipeLink(recipeId: String): Uri = Uri.parse("sizzle://recipes/$recipeId")

    /** Link that opens a support ticket's chat. */
    fun ticketLink(ticketId: String): Uri = Uri.parse("sizzle://tickets/$ticketId")

    /** One notification per ticket: a newer message replaces the previous one. */
    fun showTicket(context: Context, ticketId: String, kind: TicketKind, subject: String, senderName: String, text: String) {
        if (!canPost(context)) {
            return
        }
        val intent = Intent(Intent.ACTION_VIEW, ticketLink(ticketId), context, MainActivity::class.java)
            .addFlags(Intent.FLAG_ACTIVITY_NEW_TASK or Intent.FLAG_ACTIVITY_CLEAR_TOP)
        val pendingIntent = PendingIntent.getActivity(
            context,
            ticketId.hashCode(),
            intent,
            PendingIntent.FLAG_IMMUTABLE or PendingIntent.FLAG_UPDATE_CURRENT,
        )
        val title = when (kind) {
            TicketKind.Created -> context.getString(R.string.notification_ticket_created, senderName)
            TicketKind.UserMessage -> context.getString(R.string.notification_ticket_user_message, senderName)
            TicketKind.Reply -> context.getString(R.string.notification_ticket_reply)
            TicketKind.Closed -> context.getString(R.string.notification_ticket_closed)
        }
        val body = if (kind == TicketKind.Closed || text.isBlank()) subject else text
        val notification = NotificationCompat.Builder(context, context.getString(R.string.notification_channel_support_id))
            .setSmallIcon(R.drawable.ic_notification)
            .setColor(ContextCompat.getColor(context, R.color.accent))
            .setContentTitle(title)
            .setContentText(body)
            .setSubText(subject.takeIf { kind != TicketKind.Closed })
            .setStyle(NotificationCompat.BigTextStyle().bigText(body))
            .setCategory(NotificationCompat.CATEGORY_MESSAGE)
            .setPriority(NotificationCompat.PRIORITY_HIGH)
            .setAutoCancel(true)
            .setContentIntent(pendingIntent)
            .build()
        try {
            NotificationManagerCompat.from(context).notify(TICKET_TAG, ticketId.hashCode(), notification)
        } catch (_: SecurityException) {
            // The permission was revoked between the check and the call.
        }
    }

    /** Removes a ticket's notification once its chat is opened. */
    fun cancelTicket(context: Context, ticketId: String) {
        NotificationManagerCompat.from(context).cancel(TICKET_TAG, ticketId.hashCode())
    }

    private const val TICKET_TAG = "ticket"

    fun showNewRecipe(context: Context, recipeId: String, recipeName: String, authorName: String) {
        if (!canPost(context)) {
            return
        }
        val intent = Intent(Intent.ACTION_VIEW, recipeLink(recipeId), context, MainActivity::class.java)
            .addFlags(Intent.FLAG_ACTIVITY_NEW_TASK or Intent.FLAG_ACTIVITY_CLEAR_TOP)
        val pendingIntent = PendingIntent.getActivity(
            context,
            recipeId.hashCode(),
            intent,
            PendingIntent.FLAG_IMMUTABLE or PendingIntent.FLAG_UPDATE_CURRENT,
        )
        val notification = NotificationCompat.Builder(context, context.getString(R.string.notification_channel_new_recipes_id))
            .setSmallIcon(R.drawable.ic_notification)
            .setColor(ContextCompat.getColor(context, R.color.accent))
            .setContentTitle(context.getString(R.string.notification_posted_title, authorName))
            .setContentText(recipeName)
            .setStyle(NotificationCompat.BigTextStyle().bigText(context.getString(R.string.notification_posted, authorName, recipeName)))
            .setCategory(NotificationCompat.CATEGORY_SOCIAL)
            .setPriority(NotificationCompat.PRIORITY_HIGH)
            .setAutoCancel(true)
            .setContentIntent(pendingIntent)
            .build()
        try {
            NotificationManagerCompat.from(context).notify(recipeId.hashCode(), notification)
        } catch (_: SecurityException) {
            // The permission was revoked between the check and the call.
        }
    }
}
