import { useEffect, useRef, useState } from 'react'
import { HttpTransportType, HubConnectionBuilder, HubConnectionState, LogLevel } from '@microsoft/signalr'
import { useQueryClient } from '@tanstack/react-query'
import { useAuth } from 'react-oidc-context'
import { config, MAX_FEED_EVENTS } from '../lib/config'
import type { Alarm, Paged, SiteEvent } from '../lib/types'
import { OPEN_ALARMS_KEY } from './useAlarms'

const RETRY_DELAY_MS = 5000

/** Live site events and alarm changes over SignalR (through the gateway). */
export function useAlarmHub() {
  const auth = useAuth()
  const client = useQueryClient()
  const [events, setEvents] = useState<SiteEvent[]>([])
  const [state, setState] = useState<HubConnectionState>(HubConnectionState.Disconnected)
  const tokenRef = useRef(auth.user?.access_token)

  useEffect(() => {
    tokenRef.current = auth.user?.access_token
  }, [auth.user?.access_token])

  const isAuthenticated = auth.isAuthenticated
  useEffect(() => {
    if (!isAuthenticated) return
    const connection = new HubConnectionBuilder()
      .withUrl(`${config.gatewayUrl}/hubs/alarms`, {
        accessTokenFactory: () => tokenRef.current ?? '',
        // Negotiation takes two requests that must hit the same replica; a WebSocket alone needs no sticky sessions.
        transport: HttpTransportType.WebSockets,
        skipNegotiation: true,
      })
      .withAutomaticReconnect()
      .configureLogging(LogLevel.Warning)
      .build()

    connection.on('siteEvents', (batch: SiteEvent[]) =>
      setEvents((current) => {
        const received = new Set(batch.map((e) => e.eventId))
        return [...[...batch].reverse(), ...current.filter((e) => !received.has(e.eventId))].slice(0, MAX_FEED_EVENTS)
      }),
    )
    connection.on('alarmChanged', (alarm: Alarm) =>
      client.setQueryData<Paged<Alarm>>(OPEN_ALARMS_KEY, (page) => {
        if (!page) return page
        const others = page.items.filter((a) => a.id !== alarm.id)
        const items = alarm.state === 'Closed' ? others : [alarm, ...others]
        items.sort((a, b) => b.raisedAt.localeCompare(a.raisedAt))
        return { ...page, items, totalCount: items.length }
      }),
    )
    let disposed = false
    let retry: ReturnType<typeof setTimeout> | undefined
    const onConnected = () => {
      setState(HubConnectionState.Connected)
      // Changes pushed while disconnected are gone, so reload the list.
      void client.invalidateQueries({ queryKey: OPEN_ALARMS_KEY })
    }
    // Automatic reconnect covers neither a failed first start nor a connection that has given up.
    const start = () => {
      connection.start().then(onConnected).catch(retryLater)
    }
    const retryLater = () => {
      if (disposed) return
      setState(HubConnectionState.Disconnected)
      retry = setTimeout(start, RETRY_DELAY_MS)
    }
    connection.onreconnecting(() => setState(HubConnectionState.Reconnecting))
    connection.onreconnected(onConnected)
    connection.onclose(retryLater)
    start()

    return () => {
      disposed = true
      clearTimeout(retry)
      void connection.stop()
    }
  }, [isAuthenticated, client])

  return { events, state }
}
