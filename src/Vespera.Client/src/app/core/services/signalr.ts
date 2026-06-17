import { Injectable } from '@angular/core';
import * as signalR from '@microsoft/signalr';
import { BehaviorSubject, Observable } from 'rxjs';

export interface SubscriptionUpdate {
  subscriptionId: string;
  status: string;
}

export interface DunningWarning {
  message: string;
  subscriptionId: string;
}

@Injectable({
  providedIn: 'root',
})
export class Signalr {
  private hubConnection!: signalR.HubConnection;
  
  // Reactive entry streams for components to bind to
  private subscriptionState$ = new BehaviorSubject<SubscriptionUpdate | null>(null);
  private dunningWarning$ = new BehaviorSubject<DunningWarning | null>(null);

  constructor() {}

  /**
   * Initializes the long-polling/WebSocket transport link with the .NET Api Hub gateway
   * @param userId The unique identifying string of the current authenticated user
   */
  public initiateHubConnection(userId: string): void {
    this.hubConnection = new signalR.HubConnectionBuilder()
      .withUrl('http://localhost:5112/hubs/subscription', {
        // Enforces WebSockets fallback pipeline instantly
        skipNegotiation: true,
        transport: signalR.HttpTransportType.WebSockets
      })
      .withAutomaticReconnect() // Self-healing reconnect loops if connection degrades
      .build();

    this.hubConnection
      .start()
      .then(() => {
        console.log('⚡ SignalR connection established successfully.');
        // Securely join a targeted channel context room bounded by the user's ID
        this.registerUserContextChannel(userId);
        this.registerGlobalEventInterceptors();
      })
      .catch(err => console.error('❌ Error establishing SignalR connection:', err));
}

// Stream Exposures
  public getSubscriptionMutations(): Observable<SubscriptionUpdate | null> {
    return this.subscriptionState$.asObservable();
  }

  public getDunningWarnings(): Observable<DunningWarning | null> {
    return this.dunningWarning$.asObservable();
  }

  private registerUserContextChannel(userId: string): void {
    this.hubConnection.invoke('JoinUserGroup', userId)
      .catch(err => console.error('Error scoping group security allocation:', err));
  }

  private registerGlobalEventInterceptors(): void {
    // Intercepts the successful checkout/update hook execution
    this.hubConnection.on('SubscriptionStateMutated', (data: SubscriptionUpdate) => {
      this.subscriptionState$.next(data);
    });

    // Intercepts structural billing failures passed from ProcessPaymentFailure
    this.hubConnection.on('DunningWarningTriggered', (data: DunningWarning) => {
      this.dunningWarning$.next(data);
    });
  }

  /**
   * Disconnects clean teardowns during user logout workflows
   */
  public terminateConnection(userId: string): void {
    if (this.hubConnection) {
      this.hubConnection.invoke('LeaveUserGroup', userId).then(() => {
        this.hubConnection.stop();
      });
    }
  }
}