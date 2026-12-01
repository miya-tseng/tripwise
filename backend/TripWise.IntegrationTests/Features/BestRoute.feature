Feature: Best route for a day
  As a traveler
  I want to reorder a day into the best route with one click
  So that I spend less time travelling

  Background:
    Given a trip "Tokyo" from 2021-05-01 to 2021-05-03 exists
    And the trip has the place "fake-senso-ji" on 2021-05-01 from 09:00 to 10:00
    And the trip has the place "fake-tokyo-tower" on 2021-05-01 from 10:30 to 11:30
    And the trip has the place "fake-tokyo-skytree" on 2021-05-01 from 12:30 to 13:30

  Scenario: A shorter order is proposed without changing the day
    When I ask for the best route on 2021-05-01
    Then the response status is 200
    And the best route is shorter and visits "Tokyo Tower, Senso-ji, Tokyo Skytree"
    And the day 2021-05-01 is ordered "Senso-ji, Tokyo Tower, Tokyo Skytree"

  Scenario: Applying the best route reorders the day
    Given I asked for the best route on 2021-05-01
    When I apply the best route
    Then the response status is 204
    And the day 2021-05-01 is ordered "Tokyo Tower, Senso-ji, Tokyo Skytree"

  Scenario: Undoing puts the day back
    Given I asked for the best route on 2021-05-01
    And I applied the best route
    When I undo the best route
    Then the response status is 204
    And the day 2021-05-01 is ordered "Senso-ji, Tokyo Tower, Tokyo Skytree"

  Scenario: An activity without a place keeps its time
    Given the trip has an activity "Lunch" on 2021-05-01 from 11:45 to 12:15
    When I ask for the best route on 2021-05-01
    Then the best route keeps "Lunch" from 11:45 to 12:15

  Scenario: Times that overlap are rejected
    When I set the times on 2021-05-01 to "Senso-ji 10:30, Tokyo Tower 10:30"
    Then the response status is 409
    And the day 2021-05-01 is ordered "Senso-ji, Tokyo Tower, Tokyo Skytree"

  Scenario: A day outside the trip has no best route
    When I ask for the best route on 2021-06-01
    Then the response status is 400
