import { Component } from '@angular/core';
import { RouterModule } from '@angular/router';
import { IonTabs, IonTabBar, IonTabButton, IonLabel } from '@ionic/angular';

@Component({
  selector: 'app-tabs',
  standalone: true,
  imports: [RouterModule, IonTabs, IonTabBar, IonTabButton, IonLabel],
  template: `
    <ion-tabs>
      <ion-tab-bar slot="bottom">
        <ion-tab-button tab="habitaciones" routerLink="/tabs/habitaciones"><ion-label>Habitaciones</ion-label></ion-tab-button>
        <ion-tab-button tab="reservaciones" routerLink="/tabs/reservaciones"><ion-label>Reservas</ion-label></ion-tab-button>
        <ion-tab-button tab="restaurante" routerLink="/tabs/restaurante"><ion-label>Restaurante</ion-label></ion-tab-button>
        <ion-tab-button tab="perfil" routerLink="/tabs/perfil"><ion-label>Perfil</ion-label></ion-tab-button>
      </ion-tab-bar>
    </ion-tabs>
  `
})
export class TabsPage {}