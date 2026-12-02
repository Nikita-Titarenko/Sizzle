package com.sizzle.app.ui.screens.support

import androidx.compose.foundation.background
import androidx.compose.foundation.clickable
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.imePadding
import androidx.compose.foundation.layout.navigationBarsPadding
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.layout.statusBarsPadding
import androidx.compose.foundation.layout.widthIn
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.foundation.lazy.rememberLazyListState
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.filled.ArrowBack
import androidx.compose.material.icons.automirrored.filled.Send
import androidx.compose.material.icons.filled.Add
import androidx.compose.material3.AlertDialog
import androidx.compose.material3.ExperimentalMaterial3Api
import androidx.compose.material3.FilterChip
import androidx.compose.material3.FilterChipDefaults
import androidx.compose.material3.HorizontalDivider
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedTextField
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
import androidx.compose.material3.pulltorefresh.PullToRefreshBox
import androidx.compose.runtime.Composable
import androidx.compose.runtime.DisposableEffect
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableIntStateOf
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.saveable.rememberSaveable
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.res.stringResource
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.dp
import androidx.lifecycle.ViewModel
import androidx.lifecycle.compose.LifecycleResumeEffect
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import androidx.lifecycle.viewModelScope
import com.sizzle.app.AppContainer
import com.sizzle.app.R
import com.sizzle.app.data.TicketEvent
import com.sizzle.app.data.api.ApiFailure
import com.sizzle.app.data.api.message
import com.sizzle.app.data.api.runApi
import com.sizzle.app.data.model.CreateTicketRequest
import com.sizzle.app.data.model.SupportTicket
import com.sizzle.app.data.model.TicketMessage
import com.sizzle.app.data.model.TicketMessageRequest
import com.sizzle.app.push.Notifications
import com.sizzle.app.ui.LocalAppContainer
import com.sizzle.app.ui.appViewModel
import com.sizzle.app.ui.components.AlertBox
import com.sizzle.app.ui.components.ConfirmDialog
import com.sizzle.app.ui.components.ErrorView
import com.sizzle.app.ui.components.FieldShape
import com.sizzle.app.ui.components.Loader
import com.sizzle.app.ui.components.PrimaryButton
import com.sizzle.app.ui.components.SecondaryButton
import com.sizzle.app.ui.components.StatusKind
import com.sizzle.app.ui.components.StatusView
import com.sizzle.app.ui.components.UserAvatar
import com.sizzle.app.ui.components.sizzleFieldColors
import com.sizzle.app.ui.currentUserId
import com.sizzle.app.ui.formatDateTime
import com.sizzle.app.ui.navigation.Navigator
import com.sizzle.app.ui.parseApiInstant
import com.sizzle.app.ui.theme.Sizzle
import kotlinx.coroutines.Job
import kotlinx.coroutines.delay
import kotlinx.coroutines.isActive
import kotlinx.coroutines.launch

private const val TICKETS_PAGE_SIZE = 20
private const val MESSAGES_PAGE_SIZE = 30
private const val SUBJECT_MAX = 200
private const val MESSAGE_MAX = 4000

/** Without Firebase (no google-services.json) pushes never come, so open screens also poll. */
private const val POLL_MS = 15_000L

enum class TicketFilter(val statuses: List<String>, val label: Int) {
    Open(listOf("Open"), R.string.support_filter_open),
    Closed(listOf("Closed"), R.string.support_filter_closed),
    All(listOf("Open", "Closed"), R.string.support_filter_all),
}

/** Tickets, most recently active first: the user's own, or everyone's for an admin. */
class TicketListViewModel(private val container: AppContainer) : ViewModel() {
    var filter by mutableStateOf(TicketFilter.Open)
        private set
    var tickets by mutableStateOf<List<SupportTicket>>(emptyList())
        private set
    var total by mutableStateOf<Int?>(null)
        private set
    var loading by mutableStateOf(false)
        private set
    var refreshing by mutableStateOf(false)
        private set
    var failure by mutableStateOf<ApiFailure?>(null)
        private set

    var creating by mutableStateOf(false)
        private set
    var createFailure by mutableStateOf<ApiFailure?>(null)
        private set

    private var nextPage = 0
    private var job: Job? = null

    init {
        reload()
        viewModelScope.launch { container.ticketEvents.events.collect { refresh() } }
    }

    fun selectFilter(value: TicketFilter) {
        if (filter != value) {
            filter = value
            reload()
        }
    }

    fun reload() {
        nextPage = 0
        tickets = emptyList()
        total = null
        load()
    }

    fun loadMore() {
        if (!loading) load()
    }

    /** Pull to refresh, a push, or back on screen: the first page again, without clearing the list. */
    fun refresh(showSpinner: Boolean = false) {
        job?.cancel()
        refreshing = showSpinner
        job = viewModelScope.launch {
            runApi { container.api.getTickets(filter.statuses, 0, maxOf(TICKETS_PAGE_SIZE, tickets.size)) }
                .onSuccess {
                    tickets = it.data
                    total = it.totalSize
                    nextPage = (it.data.size + TICKETS_PAGE_SIZE - 1) / TICKETS_PAGE_SIZE
                    failure = null
                }
            refreshing = false
            loading = false
        }
    }

    private fun load() {
        job?.cancel()
        loading = true
        failure = null
        val page = nextPage
        job = viewModelScope.launch {
            runApi { container.api.getTickets(filter.statuses, page, TICKETS_PAGE_SIZE) }
                .onSuccess { result ->
                    tickets = if (page == 0) result.data else tickets + result.data.filter { t -> tickets.none { it.id == t.id } }
                    total = result.totalSize
                    nextPage = page + 1
                }
                .onFailure { failure = it as ApiFailure }
            loading = false
        }
    }

    fun create(subject: String, text: String, onCreated: (SupportTicket) -> Unit) {
        if (creating) return
        creating = true
        createFailure = null
        viewModelScope.launch {
            runApi { container.api.createTicket(CreateTicketRequest(subject.trim(), text.trim())) }
                .onSuccess {
                    if (filter == TicketFilter.Closed) filter = TicketFilter.Open
                    tickets = listOf(it) + tickets.filter { t -> t.id != it.id }
                    total = (total ?: 0) + 1
                    onCreated(it)
                }
                .onFailure { createFailure = it as ApiFailure }
            creating = false
        }
    }
}

/** The signed-in user's conversations with the Sizzle team. */
@Composable
fun SupportScreen(navigator: Navigator) {
    val vm = appViewModel(key = "support-${currentUserId()}") { TicketListViewModel(it) }
    val banned by LocalAppContainer.current.session.banned.collectAsStateWithLifecycle()
    var composing by rememberSaveable { mutableStateOf(false) }

    LifecycleResumeEffect(Unit) {
        vm.refresh()
        onPauseOrDispose { }
    }
    PollWhileVisible { vm.refresh() }

    Column(Modifier.fillMaxSize().background(Sizzle.colors.background).statusBarsPadding().navigationBarsPadding()) {
        Row(Modifier.padding(horizontal = 8.dp, vertical = 8.dp), verticalAlignment = Alignment.CenterVertically) {
            IconButton(onClick = navigator::back) {
                Icon(Icons.AutoMirrored.Filled.ArrowBack, stringResource(R.string.nav_back), tint = Sizzle.colors.text)
            }
            Text(stringResource(R.string.support_title), style = MaterialTheme.typography.headlineSmall, modifier = Modifier.weight(1f))
            IconButton(onClick = { composing = true }) {
                Icon(Icons.Filled.Add, stringResource(R.string.support_new), tint = Sizzle.colors.accent)
            }
        }
        Text(
            stringResource(if (banned) R.string.support_banned_subtitle else R.string.support_subtitle),
            color = if (banned) Sizzle.colors.danger else Sizzle.colors.muted,
            style = MaterialTheme.typography.bodyMedium,
            modifier = Modifier.padding(horizontal = 16.dp),
        )
        TicketList(
            vm = vm,
            admin = false,
            onOpen = { navigator.ticket(it.id) },
            emptyAction = { PrimaryButton(stringResource(R.string.support_new), { composing = true }) },
            modifier = Modifier.weight(1f),
        )
    }

    if (composing) {
        NewTicketDialog(
            busy = vm.creating,
            failure = vm.createFailure,
            onDismiss = { composing = false },
            onCreate = { subject, text ->
                vm.create(subject, text) {
                    composing = false
                    navigator.ticket(it.id)
                }
            },
        )
    }
}

/** Filter chips, then the tickets; shared by the support screen and the admin panel. */
@Composable
fun TicketList(
    vm: TicketListViewModel,
    admin: Boolean,
    onOpen: (SupportTicket) -> Unit,
    modifier: Modifier = Modifier,
    emptyAction: @Composable () -> Unit = {},
) {
    val c = Sizzle.colors
    Column(modifier) {
        Row(Modifier.padding(horizontal = 16.dp, vertical = 10.dp), horizontalArrangement = Arrangement.spacedBy(8.dp)) {
            TicketFilter.entries.forEach { filter ->
                FilterChip(
                    selected = vm.filter == filter,
                    onClick = { vm.selectFilter(filter) },
                    label = { Text(stringResource(filter.label)) },
                    colors = FilterChipDefaults.filterChipColors(
                        selectedContainerColor = c.accent,
                        selectedLabelColor = c.onAccent,
                        containerColor = c.surface2,
                        labelColor = c.text,
                    ),
                )
            }
        }
        val failure = vm.failure
        val total = vm.total
        PullToRefreshBox(
            isRefreshing = vm.refreshing,
            onRefresh = { vm.refresh(showSpinner = true) },
            modifier = Modifier.fillMaxSize(),
        ) {
            when {
                failure != null && vm.tickets.isEmpty() -> ErrorView(failure, vm::reload)
                total == null -> Loader()
                vm.tickets.isEmpty() -> LazyColumn(Modifier.fillMaxSize()) {
                    item {
                        StatusView(
                            stringResource(if (admin) R.string.support_empty_admin else R.string.support_empty),
                            kind = StatusKind.Empty,
                        ) { emptyAction() }
                    }
                }
                else -> LazyColumn(Modifier.fillMaxSize(), contentPadding = PaddingValues(bottom = 24.dp)) {
                    items(vm.tickets, key = { it.id }) { ticket ->
                        TicketRow(ticket, admin) { onOpen(ticket) }
                        HorizontalDivider(color = c.border)
                    }
                    if (vm.tickets.size < total) {
                        item {
                            Box(Modifier.fillMaxWidth().padding(12.dp), contentAlignment = Alignment.Center) {
                                SecondaryButton(stringResource(R.string.support_more), vm::loadMore, enabled = !vm.loading)
                            }
                        }
                    }
                }
            }
        }
    }
}

@Composable
private fun TicketRow(ticket: SupportTicket, admin: Boolean, onClick: () -> Unit) {
    val c = Sizzle.colors
    // Waiting for the reader: the last word came from the other side and the ticket is still open.
    val awaiting = !ticket.isClosed && ticket.lastMessageIsAdmin != admin
    Row(
        Modifier.fillMaxWidth().clickable(onClick = onClick).padding(horizontal = 16.dp, vertical = 12.dp),
        verticalAlignment = Alignment.Top,
    ) {
        if (admin) {
            UserAvatar(ticket.userName.ifBlank { ticket.userEmail }, ticket.imageUrl, size = 40.dp)
        }
        Column(Modifier.weight(1f).padding(start = if (admin) 12.dp else 0.dp), verticalArrangement = Arrangement.spacedBy(2.dp)) {
            Row(verticalAlignment = Alignment.CenterVertically) {
                Text(
                    ticket.subject,
                    fontWeight = FontWeight.SemiBold,
                    color = if (awaiting) c.accentText else c.text,
                    maxLines = 1,
                    overflow = TextOverflow.Ellipsis,
                    modifier = Modifier.weight(1f),
                )
                Text(formatDateTime(ticket.updatedAt), color = c.muted, style = MaterialTheme.typography.labelSmall)
            }
            if (admin) {
                Text(
                    "${ticket.userName} · ${ticket.userEmail}",
                    color = c.muted, style = MaterialTheme.typography.bodySmall, maxLines = 1, overflow = TextOverflow.Ellipsis,
                )
            }
            val prefix = if (ticket.lastMessageIsAdmin) stringResource(R.string.support_team) + ": " else ""
            Text(
                prefix + ticket.lastMessageText,
                color = c.muted, style = MaterialTheme.typography.bodySmall, maxLines = 2, overflow = TextOverflow.Ellipsis,
            )
        }
        when {
            ticket.isClosed -> Badge(stringResource(R.string.support_closed), BadgeTone.Neutral, Modifier.padding(start = 8.dp))
            awaiting -> Box(Modifier.padding(start = 10.dp, top = 6.dp).size(10.dp).clip(CircleShape).background(c.accent))
        }
    }
}

@Composable
private fun NewTicketDialog(
    busy: Boolean,
    failure: ApiFailure?,
    onDismiss: () -> Unit,
    onCreate: (String, String) -> Unit,
) {
    var subject by rememberSaveable { mutableStateOf("") }
    var text by rememberSaveable { mutableStateOf("") }
    val valid = subject.isNotBlank() && text.isNotBlank()
    AlertDialog(
        onDismissRequest = { if (!busy) onDismiss() },
        title = { Text(stringResource(R.string.support_new)) },
        text = {
            Column(verticalArrangement = Arrangement.spacedBy(12.dp)) {
                Text(stringResource(R.string.support_new_intro), color = Sizzle.colors.muted, style = MaterialTheme.typography.bodyMedium)
                OutlinedTextField(
                    value = subject,
                    onValueChange = { subject = it.take(SUBJECT_MAX) },
                    label = { Text(stringResource(R.string.support_subject)) },
                    singleLine = true,
                    shape = FieldShape,
                    colors = sizzleFieldColors(),
                    modifier = Modifier.fillMaxWidth(),
                )
                OutlinedTextField(
                    value = text,
                    onValueChange = { text = it.take(MESSAGE_MAX) },
                    label = { Text(stringResource(R.string.support_message)) },
                    minLines = 4,
                    maxLines = 8,
                    shape = FieldShape,
                    colors = sizzleFieldColors(),
                    modifier = Modifier.fillMaxWidth(),
                )
                failure?.let { AlertBox(it.message()) }
            }
        },
        confirmButton = {
            TextButton(onClick = { onCreate(subject, text) }, enabled = valid && !busy) {
                Text(stringResource(if (busy) R.string.support_sending else R.string.support_send), color = Sizzle.colors.accentText)
            }
        },
        dismissButton = {
            TextButton(onClick = onDismiss, enabled = !busy) { Text(stringResource(R.string.common_cancel)) }
        },
        containerColor = Sizzle.colors.surface,
    )
}

/** One ticket's conversation. There is no endpoint for a single ticket, so it is looked up in the list. */
class TicketViewModel(private val container: AppContainer, private val ticketId: String) : ViewModel() {
    var ticket by mutableStateOf<SupportTicket?>(null)
        private set
    var ticketMissing by mutableStateOf(false)
        private set

    /** Oldest first. */
    var messages by mutableStateOf<List<TicketMessage>>(emptyList())
        private set
    var hasEarlier by mutableStateOf(false)
        private set
    var loading by mutableStateOf(true)
        private set
    var loadFailure by mutableStateOf<ApiFailure?>(null)
        private set

    var text by mutableStateOf("")
    var sending by mutableStateOf(false)
        private set
    var closing by mutableStateOf(false)
        private set
    var failure by mutableStateOf<ApiFailure?>(null)
        private set

    /** Bumped when a message arrives at the end, so the screen scrolls to it. */
    var newAtEnd by mutableIntStateOf(0)
        private set

    private var pageIndex = 0

    init {
        load()
        viewModelScope.launch {
            container.ticketEvents.events.collect { event ->
                if (event.ticketId != ticketId) return@collect
                when (event) {
                    is TicketEvent.Closed -> ticket = ticket?.copy(status = 1)
                    else -> refreshLatest()
                }
            }
        }
    }

    fun load() {
        loading = true
        loadFailure = null
        viewModelScope.launch {
            findTicket()
            runApi { container.api.getTicketMessages(ticketId, 0, MESSAGES_PAGE_SIZE) }
                .onSuccess {
                    pageIndex = 0
                    hasEarlier = MESSAGES_PAGE_SIZE < it.totalSize
                    merge(it.data)
                    newAtEnd++
                }
                .onFailure { loadFailure = it as ApiFailure }
            loading = false
        }
    }

    /** Pages are newest first; a later page can repeat messages already shown, so they are merged by id. */
    fun loadEarlier() {
        if (loading) return
        loading = true
        viewModelScope.launch {
            val page = pageIndex + 1
            runApi { container.api.getTicketMessages(ticketId, page, MESSAGES_PAGE_SIZE) }
                .onSuccess {
                    pageIndex = page
                    hasEarlier = (page + 1) * MESSAGES_PAGE_SIZE < it.totalSize
                    merge(it.data)
                }
                .onFailure { failure = it as ApiFailure }
            loading = false
        }
    }

    /** A push or the poll: the newest messages and the ticket's status. */
    fun refreshLatest() {
        viewModelScope.launch {
            val before = messages.lastOrNull()?.id
            runApi { container.api.getTicketMessages(ticketId, 0, MESSAGES_PAGE_SIZE) }.onSuccess {
                merge(it.data)
                if (messages.lastOrNull()?.id != before) newAtEnd++
            }
            findTicket()
        }
    }

    fun send() {
        val body = text.trim()
        if (body.isEmpty() || sending || ticket?.isClosed == true) return
        sending = true
        failure = null
        viewModelScope.launch {
            runApi { container.api.sendTicketMessage(ticketId, TicketMessageRequest(body)) }
                .onSuccess {
                    text = ""
                    merge(listOf(it))
                    newAtEnd++
                }
                .onFailure { failure = it as ApiFailure }
            sending = false
        }
    }

    fun close() {
        if (closing) return
        closing = true
        failure = null
        viewModelScope.launch {
            runApi { container.api.closeTicket(ticketId) }
                .onSuccess { ticket = ticket?.copy(status = 1) }
                .onFailure { failure = it as ApiFailure }
            closing = false
        }
    }

    private suspend fun findTicket() {
        runApi { container.api.getTickets(TicketFilter.All.statuses, 0, 100) }.onSuccess { page ->
            val found = page.data.firstOrNull { it.id == ticketId }
            ticket = found ?: ticket
            ticketMissing = found == null && ticket == null
        }
    }

    private fun merge(incoming: List<TicketMessage>) {
        val byId = LinkedHashMap<String, TicketMessage>()
        (messages + incoming).forEach { byId[it.id] = it }
        messages = byId.values.sortedBy { parseApiInstant(it.createdAt)?.toEpochMilli() ?: 0L }
    }
}

@OptIn(ExperimentalMaterial3Api::class)
@Composable
fun TicketScreen(ticketId: String, navigator: Navigator) {
    val container = LocalAppContainer.current
    val context = LocalContext.current
    val vm = appViewModel(key = "ticket-$ticketId") { TicketViewModel(it, ticketId) }
    val session by container.session.session.collectAsStateWithLifecycle()
    val admin = session?.isAdmin == true
    val userId = session?.userId
    val c = Sizzle.colors
    val listState = rememberLazyListState()
    var confirmClose by rememberSaveable { mutableStateOf(false) }

    // While the chat is on screen, its pushes refresh it instead of showing a notification.
    DisposableEffect(ticketId) {
        container.ticketEvents.openTicketId = ticketId
        Notifications.cancelTicket(context, ticketId)
        onDispose { if (container.ticketEvents.openTicketId == ticketId) container.ticketEvents.openTicketId = null }
    }
    LifecycleResumeEffect(ticketId) {
        container.ticketEvents.openTicketId = ticketId
        vm.refreshLatest()
        onPauseOrDispose { container.ticketEvents.openTicketId = null }
    }
    PollWhileVisible { vm.refreshLatest() }
    LaunchedEffect(vm.newAtEnd) {
        val count = listState.layoutInfo.totalItemsCount
        if (count > 0) listState.animateScrollToItem(count - 1)
    }

    val ticket = vm.ticket
    Column(Modifier.fillMaxSize().background(c.background).statusBarsPadding().navigationBarsPadding().imePadding()) {
        Row(Modifier.padding(horizontal = 8.dp, vertical = 8.dp), verticalAlignment = Alignment.CenterVertically) {
            IconButton(onClick = navigator::back) {
                Icon(Icons.AutoMirrored.Filled.ArrowBack, stringResource(R.string.nav_back), tint = c.text)
            }
            Column(Modifier.weight(1f)) {
                Text(
                    ticket?.subject ?: stringResource(R.string.support_title),
                    style = MaterialTheme.typography.titleMedium, maxLines = 1, overflow = TextOverflow.Ellipsis,
                )
                if (ticket != null) {
                    val opened = stringResource(R.string.support_opened, formatDateTime(ticket.createdAt))
                    Text(
                        if (admin) "${ticket.userName} · ${ticket.userEmail} · $opened" else opened,
                        color = c.muted, style = MaterialTheme.typography.bodySmall, maxLines = 1, overflow = TextOverflow.Ellipsis,
                    )
                }
            }
            when {
                ticket?.isClosed == true -> Badge(stringResource(R.string.support_closed), BadgeTone.Neutral, Modifier.padding(end = 8.dp))
                admin && ticket != null -> TextButton(onClick = { confirmClose = true }, enabled = !vm.closing) {
                    Text(stringResource(R.string.support_close), color = c.danger)
                }
            }
        }
        HorizontalDivider(color = c.border)

        val loadFailure = vm.loadFailure
        Box(Modifier.weight(1f)) {
            when {
                loadFailure != null && vm.messages.isEmpty() -> ErrorView(loadFailure, vm::load)
                vm.ticketMissing && vm.messages.isEmpty() && !vm.loading ->
                    StatusView(stringResource(R.string.support_not_found), kind = StatusKind.Empty)
                vm.loading && vm.messages.isEmpty() -> Loader()
                else -> LazyColumn(
                    state = listState,
                    modifier = Modifier.fillMaxSize(),
                    contentPadding = PaddingValues(16.dp),
                    verticalArrangement = Arrangement.spacedBy(10.dp),
                ) {
                    if (vm.hasEarlier) {
                        item {
                            Box(Modifier.fillMaxWidth(), contentAlignment = Alignment.Center) {
                                TextButton(onClick = vm::loadEarlier, enabled = !vm.loading) {
                                    Text(stringResource(R.string.support_earlier), color = c.accentText)
                                }
                            }
                        }
                    }
                    items(vm.messages, key = { it.id }) { message -> MessageBubble(message, mine = message.senderId == userId) }
                }
            }
        }

        vm.failure?.let { AlertBox(it.message(), Modifier.padding(horizontal = 16.dp, vertical = 4.dp)) }
        if (ticket?.isClosed == true) {
            HorizontalDivider(color = c.border)
            Text(
                stringResource(if (admin) R.string.support_closed_note_admin else R.string.support_closed_note),
                color = c.muted,
                style = MaterialTheme.typography.bodyMedium,
                modifier = Modifier.fillMaxWidth().padding(16.dp),
            )
        } else {
            HorizontalDivider(color = c.border)
            Row(Modifier.padding(horizontal = 12.dp, vertical = 8.dp), verticalAlignment = Alignment.CenterVertically) {
                OutlinedTextField(
                    value = vm.text,
                    onValueChange = { vm.text = it.take(MESSAGE_MAX) },
                    placeholder = { Text(stringResource(R.string.support_message_placeholder)) },
                    maxLines = 5,
                    shape = FieldShape,
                    colors = sizzleFieldColors(),
                    modifier = Modifier.weight(1f),
                )
                IconButton(onClick = vm::send, enabled = vm.text.isNotBlank() && !vm.sending) {
                    Icon(
                        Icons.AutoMirrored.Filled.Send,
                        stringResource(R.string.support_send_message),
                        tint = if (vm.text.isNotBlank() && !vm.sending) c.accent else c.muted,
                    )
                }
            }
        }
    }

    if (confirmClose && ticket != null) {
        ConfirmDialog(
            text = stringResource(R.string.support_confirm_close, ticket.subject),
            confirm = stringResource(R.string.support_close),
            onConfirm = vm::close,
            onDismiss = { confirmClose = false },
        )
    }
}

@Composable
private fun MessageBubble(message: TicketMessage, mine: Boolean) {
    val c = Sizzle.colors
    Row(Modifier.fillMaxWidth(), horizontalArrangement = if (mine) Arrangement.End else Arrangement.Start, verticalAlignment = Alignment.Bottom) {
        if (!mine) {
            UserAvatar(message.senderName.ifBlank { "?" }, message.senderImageUrl, size = 28.dp)
        }
        Column(
            Modifier.padding(start = if (mine) 0.dp else 8.dp).widthIn(max = 300.dp)
                .clip(RoundedCornerShape(14.dp))
                .background(if (mine) c.accentSoft else c.surface2)
                .padding(horizontal = 12.dp, vertical = 8.dp),
        ) {
            Row(verticalAlignment = Alignment.CenterVertically, horizontalArrangement = Arrangement.spacedBy(6.dp)) {
                Text(
                    if (mine) stringResource(R.string.support_you) else message.senderName,
                    fontWeight = FontWeight.SemiBold, style = MaterialTheme.typography.labelMedium,
                )
                if (message.isAdminMessage) Badge(stringResource(R.string.support_team), BadgeTone.Accent)
            }
            Text(message.text, style = MaterialTheme.typography.bodyMedium, modifier = Modifier.padding(vertical = 2.dp))
            Text(formatDateTime(message.createdAt), color = c.muted, style = MaterialTheme.typography.labelSmall)
        }
    }
}

enum class BadgeTone { Neutral, Good, Accent, Bad }

/** Small rounded label, like the website's .badge. */
@Composable
fun Badge(text: String, tone: BadgeTone, modifier: Modifier = Modifier) {
    val c = Sizzle.colors
    val (background, foreground) = when (tone) {
        BadgeTone.Neutral -> c.surface3 to c.muted
        BadgeTone.Good -> c.success.copy(alpha = 0.18f) to c.success
        BadgeTone.Accent -> c.accentSoft to c.accentText
        BadgeTone.Bad -> c.dangerSoft to c.danger
    }
    Text(
        text,
        color = foreground,
        style = MaterialTheme.typography.labelSmall,
        fontWeight = FontWeight.SemiBold,
        maxLines = 1,
        modifier = modifier.clip(CircleShape).background(background).padding(horizontal = 8.dp, vertical = 2.dp),
    )
}

/** Runs [block] every [POLL_MS] while the screen is resumed. */
@Composable
private fun PollWhileVisible(block: () -> Unit) {
    var resumed by remember { mutableStateOf(false) }
    LifecycleResumeEffect(Unit) {
        resumed = true
        onPauseOrDispose { resumed = false }
    }
    LaunchedEffect(resumed) {
        while (resumed && isActive) {
            delay(POLL_MS)
            block()
        }
    }
}
